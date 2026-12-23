using At.luki0606.ClassPulse.Data;
using At.luki0606.ClassPulse.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace At.luki0606.ClassPulse.ViewModels
{
    /// <summary>
    /// View model of the settings page. Changes apply and persist immediately.
    /// </summary>
    public partial class SettingsViewModel : ViewModelBase
    {
        private readonly ISettingsService _settingsService;
        private readonly IThemeService _themeService;
        private readonly INavigationService _navigationService;
        private readonly IDialogService _dialogService;
        private bool _isUpdatingLabels;
        private int _isShowingSaveError;

        /// <summary>
        /// The selected theme.
        /// </summary>
        [ObservableProperty]
        private ThemeOption? _selectedThemeOption;

        /// <summary>
        /// The selected language.
        /// </summary>
        [ObservableProperty]
        private LanguageOption? _selectedLanguageOption;

        /// <summary>
        /// Gets the selectable themes with labels in the current language.
        /// </summary>
        public List<ThemeOption> AvailableThemes { get; private set; }
        /// <summary>
        /// Gets the selectable languages with labels in the current language.
        /// </summary>
        public List<LanguageOption> AvailableLanguages { get; private set; }

        /// <summary>
        /// Initializes a new instance with the selections matching the current theme and language.
        /// </summary>
        /// <param name="settingsService">The service that persists changes.</param>
        /// <param name="themeService">The service that reads and applies the UI theme.</param>
        /// <param name="navigationService">The service that changes the page.</param>
        /// <param name="dialogService">The service that reports save failures.</param>
        public SettingsViewModel(
            ISettingsService settingsService,
            IThemeService themeService,
            INavigationService navigationService,
            IDialogService dialogService)
        {
            _settingsService = settingsService;
            _themeService = themeService;
            _navigationService = navigationService;
            _dialogService = dialogService;

            AvailableThemes = BuildThemeOptions();
            AvailableLanguages = BuildLanguageOptions();

            string currentTheme = _themeService.CurrentTheme;
            _selectedThemeOption = AvailableThemes.FirstOrDefault(t => t.Code == currentTheme) ?? AvailableThemes[0];

            string currentCode = Thread.CurrentThread.CurrentUICulture.TwoLetterISOLanguageName;
            _selectedLanguageOption = AvailableLanguages.FirstOrDefault(l => l.Code == currentCode) ?? AvailableLanguages[0];
        }

        partial void OnSelectedThemeOptionChanged(ThemeOption? value)
        {
            if (_isUpdatingLabels || value == null)
            {
                return;
            }

            _themeService.ApplyTheme(value.Code);
            PersistCurrentSettings();
        }

        partial void OnSelectedLanguageOptionChanged(LanguageOption? value)
        {
            if (_isUpdatingLabels || value == null)
            {
                return;
            }

            CultureInfo cultureInfo = new(value.Code);
            CultureInfo.DefaultThreadCurrentCulture = cultureInfo;
            CultureInfo.DefaultThreadCurrentUICulture = cultureInfo;
            Thread.CurrentThread.CurrentCulture = cultureInfo;
            Thread.CurrentThread.CurrentUICulture = cultureInfo;
            Resources.Resources.Culture = cultureInfo;

            UpdateOptionLabels();
            PersistCurrentSettings();
        }

        private void PersistCurrentSettings()
        {
            string themeStr = SelectedThemeOption?.Code ?? "System";
            string langStr = SelectedLanguageOption?.Code ?? "de";

            if (!_settingsService.SaveSettings(new AppSettings
            {
                Theme = themeStr,
                Language = langStr
            }, out string? errorMessage))
            {
                _ = ShowSaveErrorAsync(errorMessage);
            }
        }

        private async Task ShowSaveErrorAsync(string? errorMessage)
        {
            if (Interlocked.Exchange(ref _isShowingSaveError, 1) != 0)
            {
                return;
            }

            try
            {
                await _dialogService.ShowMessageAsync(
                    Resources.Resources.Dialog_SettingsSaveFailed_Title,
                    string.Format(CultureInfo.CurrentCulture, CompositeFormat.Parse(Resources.Resources.Dialog_SettingsSaveFailed_Message), errorMessage));
            }
            catch (Exception)
            {
                // Best-effort error dialog; avoid unobserved task exceptions from property change handlers.
            }
            finally
            {
                Interlocked.Exchange(ref _isShowingSaveError, 0);
            }
        }

        private void UpdateOptionLabels()
        {
            _isUpdatingLabels = true;
            try
            {
                AvailableThemes = BuildThemeOptions();
                AvailableLanguages = BuildLanguageOptions();

                OnPropertyChanged(nameof(AvailableThemes));
                OnPropertyChanged(nameof(AvailableLanguages));

                string currentTheme = _themeService.CurrentTheme;
                SelectedThemeOption = AvailableThemes.FirstOrDefault(t => t.Code == currentTheme) ?? AvailableThemes[0];

                string currentCode = Thread.CurrentThread.CurrentUICulture.TwoLetterISOLanguageName;
                SelectedLanguageOption = AvailableLanguages.FirstOrDefault(l => l.Code == currentCode) ?? AvailableLanguages[0];

                OnPropertyChanged(nameof(SelectedThemeOption));
                OnPropertyChanged(nameof(SelectedLanguageOption));
            }
            finally
            {
                _isUpdatingLabels = false;
            }
        }

        private static List<ThemeOption> BuildThemeOptions()
        {
            return [
            new("System", Resources.Resources.Label_System),
            new("Light", Resources.Resources.Label_Light),
            new("Dark", Resources.Resources.Label_Dark)
        ];
        }

        private static List<LanguageOption> BuildLanguageOptions()
        {
            return [
            new("de", Resources.Resources.Label_German),
            new("en", Resources.Resources.Label_English)
        ];
        }

        [RelayCommand]
        private void BackToHome()
        {
            _navigationService.NavigateToHome();
        }
    }

    /// <summary>
    /// A selectable theme.
    /// </summary>
    /// <param name="Code">The persisted theme code (<c>System</c>, <c>Light</c>, or <c>Dark</c>).</param>
    /// <param name="Label">The label in the current language.</param>
    public record ThemeOption(string Code, string Label)
    {
        /// <summary>
        /// Returns the label.
        /// </summary>
        /// <returns>The value of <see cref="Label"/>.</returns>
        public override string ToString()
        {
            return Label;
        }
    }

    /// <summary>
    /// A selectable UI language.
    /// </summary>
    /// <param name="Code">The two-letter language code.</param>
    /// <param name="Label">The label in the current language.</param>
    public record LanguageOption(string Code, string Label)
    {
        /// <summary>
        /// Returns the label.
        /// </summary>
        /// <returns>The value of <see cref="Label"/>.</returns>
        public override string ToString()
        {
            return Label;
        }
    }
}
