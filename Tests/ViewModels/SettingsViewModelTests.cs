using At.luki0606.ClassPulse.Services;
using At.luki0606.ClassPulse.Tests.Stubs;
using At.luki0606.ClassPulse.ViewModels;
using System.Globalization;

namespace At.luki0606.ClassPulse.Tests.ViewModels
{
    [TestFixture]
    internal sealed class SettingsViewModelTests
    {
        private CultureInfo _originalCulture = null!;
        private CultureInfo _originalUiCulture = null!;
        private CultureInfo? _originalResourceCulture;

        [SetUp]
        public void SetUp()
        {
            _originalCulture = Thread.CurrentThread.CurrentCulture;
            _originalUiCulture = Thread.CurrentThread.CurrentUICulture;
            _originalResourceCulture = Resources.Resources.Culture;
        }

        [TearDown]
        public void TearDown()
        {
            Thread.CurrentThread.CurrentCulture = _originalCulture;
            Thread.CurrentThread.CurrentUICulture = _originalUiCulture;
            Resources.Resources.Culture = _originalResourceCulture;
        }

        [Test]
        public void SelectedLanguageOption_WhenSaveFails_ReportsError()
        {
            string existingDirectoryPath = Path.Combine(Path.GetTempPath(), $"dir_as_file_{Guid.NewGuid()}");
            Directory.CreateDirectory(existingDirectoryPath);
            try
            {
                SettingsService settingsService = new(existingDirectoryPath);
                ThemeServiceStub themeService = new();
                NavigationServiceStub navigationService = new();
                DialogServiceStub dialogService = new();
                UpdateCheckServiceStub updateCheckService = new();
                SettingsViewModel viewModel = new(settingsService, themeService, navigationService, dialogService, updateCheckService);

                LanguageOption targetLanguage = viewModel.AvailableLanguages.First(l => l.Code != viewModel.SelectedLanguageOption?.Code);
                viewModel.SelectedLanguageOption = targetLanguage;

                Assert.That(dialogService.ShownMessages, Has.Count.EqualTo(1));
                Assert.That(dialogService.ShownMessages[0].Title, Is.EqualTo(Resources.Resources.Dialog_SettingsSaveFailed_Title));
            }
            finally
            {
                if (Directory.Exists(existingDirectoryPath))
                {
                    Directory.Delete(existingDirectoryPath, recursive: true);
                }
            }
        }

        [Test]
        public void SelectedThemeOption_WhenChanged_AppliesThemeViaServiceAndPersists()
        {
            string settingsPath = Path.Combine(Path.GetTempPath(), $"settings_theme_{Guid.NewGuid()}.json");
            try
            {
                SettingsService settingsService = new(settingsPath);
                ThemeServiceStub themeService = new();
                NavigationServiceStub navigationService = new();
                DialogServiceStub dialogService = new();
                UpdateCheckServiceStub updateCheckService = new();
                SettingsViewModel viewModel = new(settingsService, themeService, navigationService, dialogService, updateCheckService);

                ThemeOption darkOption = viewModel.AvailableThemes.First(t => t.Code == "Dark");
                viewModel.SelectedThemeOption = darkOption;

                Assert.That(themeService.CurrentTheme, Is.EqualTo("Dark"));
                Assert.That(themeService.AppliedThemes, Does.Contain("Dark"));
                Assert.That(settingsService.LoadSettings().Theme, Is.EqualTo("Dark"));
                Assert.That(dialogService.ShownMessages, Is.Empty);
            }
            finally
            {
                if (File.Exists(settingsPath))
                {
                    File.Delete(settingsPath);
                }
            }
        }
        [Test]
        public void CheckForUpdatesOnStartup_WhenToggled_PersistsToSettings()
        {
            string settingsPath = Path.Combine(Path.GetTempPath(), $"settings_updates_{Guid.NewGuid()}.json");
            try
            {
                SettingsService settingsService = new(settingsPath);
                UpdateCheckServiceStub updateCheckService = new() { CurrentVersion = "1.1.0" };
                SettingsViewModel viewModel = new(settingsService, new ThemeServiceStub(), new NavigationServiceStub(), new DialogServiceStub(), updateCheckService);

                Assert.That(viewModel.CheckForUpdatesOnStartup, Is.True);
                Assert.That(viewModel.AppVersionText, Does.Contain("1.1.0"));

                viewModel.CheckForUpdatesOnStartup = false;

                Assert.That(settingsService.LoadSettings().CheckForUpdatesOnStartup, Is.False);
            }
            finally
            {
                if (File.Exists(settingsPath))
                {
                    File.Delete(settingsPath);
                }
            }
        }
    }
}
