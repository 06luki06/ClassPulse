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
                NavigationServiceStub navigationService = new();
                DialogServiceStub dialogService = new();
                SettingsViewModel viewModel = new(settingsService, navigationService, dialogService);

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
    }
}
