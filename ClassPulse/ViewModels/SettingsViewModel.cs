using At.luki0606.ClassPulse.Data;
using At.luki0606.ClassPulse.Services;
using Avalonia;
using Avalonia.Styling;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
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
        public SettingsViewModel(SettingsService settingsService, INavigationService navigationService)
        {
            _settingsService = settingsService;
            _navigationService = navigationService;

            AvailableThemes = BuildThemeOptions();
            AvailableLanguages = BuildLanguageOptions();

            ThemeVariant currentTheme = Application.Current?.RequestedThemeVariant ?? ThemeVariant.Default;
            _selectedThemeOption = AvailableThemes.FirstOrDefault(t => t.Variant == currentTheme) ?? AvailableThemes[0];

            string currentCode = Thread.CurrentThread.CurrentUICulture.TwoLetterISOLanguageName;
            _selectedLanguageOption = AvailableLanguages.FirstOrDefault(l => l.Code == currentCode) ?? AvailableLanguages[0];
        }

        partial void OnSelectedThemeOptionChanged(ThemeOption? value)
        {
            if (Application.Current != null && value != null)
            {
                Application.Current.RequestedThemeVariant = value.Variant;
                PersistCurrentSettings();
            }
        }

        partial void OnSelectedLanguageOptionChanged(LanguageOption? value)
        {
            if (value == null)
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
            string themeStr = SelectedThemeOption?.Variant == ThemeVariant.Dark ? "Dark" :
                              SelectedThemeOption?.Variant == ThemeVariant.Light ? "Light" : "System";

            string langStr = SelectedLanguageOption?.Code ?? "de";

            _settingsService.SaveSettings(new AppSettings
            {
                Theme = themeStr,
                Language = langStr
            });
        }

        private void UpdateOptionLabels()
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
