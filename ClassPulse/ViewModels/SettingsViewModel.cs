using At.luki0606.ClassPulse.Data;
using At.luki0606.ClassPulse.Services;
using Avalonia;
using Avalonia.Styling;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading;

namespace At.luki0606.ClassPulse.ViewModels
{
    /// <summary>
    /// View model of the settings page. Changes apply and persist immediately.
    /// </summary>
    public partial class SettingsViewModel : ViewModelBase
    {
        private readonly SettingsService _settingsService;
        private readonly INavigationService _navigationService;
        private readonly IDialogService _dialogService;
        private bool _isUpdatingLabels;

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
        /// <param name="navigationService">The service that changes the page.</param>
        /// <param name="dialogService">The service that reports save failures.</param>
        public SettingsViewModel(SettingsService settingsService, INavigationService navigationService, IDialogService dialogService)
        {
            _settingsService = settingsService;
            _navigationService = navigationService;
            _dialogService = dialogService;

            AvailableThemes = BuildThemeOptions();
            AvailableLanguages = BuildLanguageOptions();

            ThemeVariant currentTheme = Application.Current?.RequestedThemeVariant ?? ThemeVariant.Default;
            _selectedThemeOption = AvailableThemes.FirstOrDefault(t => t.Variant == currentTheme) ?? AvailableThemes[0];

            string currentCode = Thread.CurrentThread.CurrentUICulture.TwoLetterISOLanguageName;
            _selectedLanguageOption = AvailableLanguages.FirstOrDefault(l => l.Code == currentCode) ?? AvailableLanguages[0];
        }

        partial void OnSelectedThemeOptionChanged(ThemeOption? value)
        {
            if (_isUpdatingLabels)
            {
                return;
            }

            if (Application.Current != null && value != null)
            {
                Application.Current.RequestedThemeVariant = value.Variant;
                PersistCurrentSettings();
            }
        }

        partial void OnSelectedLanguageOptionChanged(LanguageOption? value)
        {
            if (_isUpdatingLabels || value == null)
            {
                return;
            }

            CultureInfo cultureInfo = new(value.Code);
            Thread.CurrentThread.CurrentCulture = cultureInfo;
            Thread.CurrentThread.CurrentUICulture = cultureInfo;
            Resources.Resources.Culture = cultureInfo;

            UpdateOptionLabels();
            PersistCurrentSettings();
        }

        private void PersistCurrentSettings()
        {
            string themeStr;
            if (SelectedThemeOption?.Variant == ThemeVariant.Dark)
            {
                themeStr = "Dark";
            }
            else if (SelectedThemeOption?.Variant == ThemeVariant.Light)
            {
                themeStr = "Light";
            }
            else
            {
                themeStr = "System";
            }

            string langStr = SelectedLanguageOption?.Code ?? "de";

            if (!_settingsService.SaveSettings(new AppSettings
            {
                Theme = themeStr,
                Language = langStr
            }, out string? errorMessage))
            {
                _ = _dialogService.ShowMessageAsync(
                    Resources.Resources.Dialog_SettingsSaveFailed_Title,
                    string.Format(CultureInfo.CurrentCulture, CompositeFormat.Parse(Resources.Resources.Dialog_SettingsSaveFailed_Message), errorMessage));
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

                ThemeVariant? currentTheme = Application.Current?.RequestedThemeVariant;
                SelectedThemeOption = AvailableThemes.FirstOrDefault(t => t.Variant == currentTheme) ?? AvailableThemes[0];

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
            new(ThemeVariant.Default, Resources.Resources.Label_System),
            new(ThemeVariant.Light, Resources.Resources.Label_Light),
            new(ThemeVariant.Dark, Resources.Resources.Label_Dark)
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
    /// <param name="Variant">The Avalonia theme variant.</param>
    /// <param name="Label">The label in the current language.</param>
    public record ThemeOption(ThemeVariant Variant, string Label)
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
