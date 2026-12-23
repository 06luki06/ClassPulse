using At.luki0606.ClassPulse.Data;
using At.luki0606.ClassPulse.Data.Entities;
using At.luki0606.ClassPulse.Services;
using At.luki0606.ClassPulse.Tests.Stubs;
using At.luki0606.ClassPulse.ViewModels;

namespace At.luki0606.ClassPulse.Tests.ViewModels
{
    [TestFixture]
    internal sealed class MainWindowViewModelTests
    {
        private ClassServiceStub _classService;
        private AssessmentServiceStub _assessmentService;
        private DialogServiceStub _dialogService;
        private NavigationServiceStub _navigationService;
        private UpdateCheckServiceStub _updateCheckService;
        private SettingsService _settingsService;
        private string _settingsFilePath;
        private MainWindowViewModel _viewModel;
        private SchoolClass _schoolClass;

        [SetUp]
        public async Task SetUp()
        {
            _classService = new ClassServiceStub();
            _assessmentService = new AssessmentServiceStub();
            _dialogService = new DialogServiceStub();
            _navigationService = new NavigationServiceStub();
            _updateCheckService = new UpdateCheckServiceStub();

            _settingsFilePath = Path.Combine(Path.GetTempPath(), $"settings_test_{Guid.NewGuid()}.json");
            _settingsService = new SettingsService(_settingsFilePath);
            HomeViewModel homeViewModel = new(_classService, _dialogService, _assessmentService, _navigationService);
            _viewModel = new MainWindowViewModel(homeViewModel, _settingsService, new ThemeServiceStub(), _navigationService, _dialogService, _updateCheckService);

            _schoolClass = await _classService.CreateClassAsync("1A", "2025/2026");
            await _classService.AddStudentToSchoolClassAsync(_schoolClass.Id, "Max", "Mustermann");
        }

        [TearDown]
        public void TearDown()
        {
            if (File.Exists(_settingsFilePath))
            {
                File.Delete(_settingsFilePath);
            }
        }

        [Test]
        public async Task InitializeAsync_LoadsStartPage()
        {
            await _viewModel.InitializeAsync();

            Assert.That(_viewModel.CurrentView, Is.SameAs(_viewModel.HomeVm));
            Assert.That(_viewModel.HomeVm.SchoolClasses, Has.Count.EqualTo(1));
        }

        [Test]
        public async Task NavigateToClassDetailAsync_ShowsAndLoadsPage()
        {
            ClassDetailViewModel page = CreateClassPage();

            await _viewModel.NavigateToClassDetailAsync(page);

            Assert.That(_viewModel.CurrentView, Is.SameAs(page));
            Assert.That(page.StudentRows, Has.Count.EqualTo(1));
        }

        [Test]
        public async Task NavigateToClassDetailAsync_AgainAfterChange_ReloadsPage()
        {
            ClassDetailViewModel page = CreateClassPage();
            await _viewModel.NavigateToClassDetailAsync(page);
            await _classService.AddStudentToSchoolClassAsync(_schoolClass.Id, "Erika", "Musterfrau");

            await _viewModel.NavigateToClassDetailAsync(page);

            Assert.That(page.StudentRows, Has.Count.EqualTo(2));
        }

        [Test]
        public async Task NavigateToStudentDetailAsync_ShowsAndLoadsPage()
        {
            Student student = (await _classService.GetStudentsByClassIdAsync(_schoolClass.Id))[0];
            StudentDetailViewModel page = new(student.Id, CreateClassPage(), _classService, _assessmentService, _dialogService, _navigationService);

            await _viewModel.NavigateToStudentDetailAsync(page);

            Assert.That(_viewModel.CurrentView, Is.SameAs(page));
            Assert.That(page.StudentName, Is.EqualTo("Max Mustermann"));
        }

        [Test]
        public async Task NavigateToHome_DoesNotReloadStartPage()
        {
            await _viewModel.InitializeAsync();
            await _classService.CreateClassAsync("2B", "2025/2026");

            _viewModel.NavigateToHome();

            Assert.That(_viewModel.HomeVm.SchoolClasses, Has.Count.EqualTo(1));
        }

        [Test]
        public void NavigateToClassDetailAsync_WhenLoadFails_ShowsErrorAndDoesNotThrow()
        {
            _classService.ReadException = new InvalidOperationException("Datenbank nicht erreichbar");
            ClassDetailViewModel page = CreateClassPage();

            Assert.That(async () => await _viewModel.NavigateToClassDetailAsync(page), Throws.Nothing);

            Assert.That(_viewModel.CurrentView, Is.SameAs(page));
            Assert.That(_dialogService.ShownMessages, Has.Count.EqualTo(1));
            Assert.That(_dialogService.ShownMessages[0].Title, Is.EqualTo(Resources.Resources.Dialog_LoadFailed_Title));
            Assert.That(_dialogService.ShownMessages[0].Message, Does.Contain("Datenbank nicht erreichbar"));
        }

        [Test]
        public void InitializeAsync_WhenLoadFails_ShowsErrorAndDoesNotThrow()
        {
            _classService.ReadException = new InvalidOperationException("Datenbank nicht erreichbar");

            Assert.That(async () => await _viewModel.InitializeAsync(), Throws.Nothing);

            Assert.That(_dialogService.ShownMessages, Has.Count.EqualTo(1));
            Assert.That(_dialogService.ShownMessages[0].Title, Is.EqualTo(Resources.Resources.Dialog_LoadFailed_Title));
        }

        [Test]
        public async Task InitializeAsync_WhenSettingsLoadFailed_ShowsSettingsErrorOnce()
        {
            string settingsFilePath = Path.Combine(Path.GetTempPath(), $"settings_test_{Guid.NewGuid()}.json");
            try
            {
                await File.WriteAllTextAsync(settingsFilePath, "{ invalid json");
                SettingsService settingsService = new(settingsFilePath);
                settingsService.LoadSettings();

                HomeViewModel homeViewModel = new(_classService, _dialogService, _assessmentService, _navigationService);
                MainWindowViewModel viewModel = new(homeViewModel, settingsService, new ThemeServiceStub(), _navigationService, _dialogService, _updateCheckService);

                await viewModel.InitializeAsync();
                await viewModel.InitializeAsync();

                Assert.That(_dialogService.ShownMessages, Has.Count.EqualTo(1));
                Assert.That(_dialogService.ShownMessages[0].Title, Is.EqualTo(Resources.Resources.Dialog_SettingsLoadFailed_Title));
            }
            finally
            {
                if (File.Exists(settingsFilePath))
                {
                    File.Delete(settingsFilePath);
                }

                string corruptBackupPath = $"{settingsFilePath}.corrupt";
                if (File.Exists(corruptBackupPath))
                {
                    File.Delete(corruptBackupPath);
                }
            }
        }

        [Test]
        public async Task InitializeAsync_WhenUpdateAvailable_ShowsBannerAndSupportsOpenAndDismiss()
        {
            Uri releaseUrl = new("https://github.com/06luki06/ClassPulse/releases/tag/v1.2.0");
            _updateCheckService.NextUpdate = new UpdateInfo("1.2.0", releaseUrl);

            await _viewModel.InitializeAsync();

            Assert.Multiple(() =>
            {
                Assert.That(_viewModel.HasAvailableUpdate, Is.True);
                Assert.That(_viewModel.UpdateAvailableMessage, Does.Contain("1.2.0"));
            });

            _viewModel.OpenUpdateReleaseCommand.Execute(null);
            Assert.That(_updateCheckService.OpenedReleaseUrls, Is.EqualTo(new[] { releaseUrl }));

            _viewModel.DismissUpdateNotificationCommand.Execute(null);
            Assert.That(_viewModel.HasAvailableUpdate, Is.False);
        }

        [Test]
        public async Task InitializeAsync_WhenUpdateCheckDisabledInSettings_DoesNotCheckForUpdates()
        {
            _settingsService.SaveSettings(new AppSettings { CheckForUpdatesOnStartup = false }, out _);
            _updateCheckService.NextUpdate = new UpdateInfo("1.2.0", new Uri("https://github.com/06luki06/ClassPulse/releases/tag/v1.2.0"));

            await _viewModel.InitializeAsync();

            Assert.Multiple(() =>
            {
                Assert.That(_updateCheckService.CheckCallCount, Is.EqualTo(0));
                Assert.That(_viewModel.HasAvailableUpdate, Is.False);
            });
        }

        [Test]
        public void InitializeAsync_WhenUpdateCheckThrows_FailsSilentlyWithoutDialog()
        {
            _updateCheckService.CheckException = new InvalidOperationException("Network error");

            Assert.That(async () => await _viewModel.InitializeAsync(), Throws.Nothing);

            Assert.Multiple(() =>
            {
                Assert.That(_viewModel.HasAvailableUpdate, Is.False);
                Assert.That(_dialogService.ShownMessages, Is.Empty);
            });
        }

        [Test]
        public async Task InstallUpdateCommand_WhenDownloadAndLaunchSucceed_RequestsShutdown()
        {
            Uri releaseUrl = new("https://github.com/06luki06/ClassPulse/releases/tag/v1.2.0");
            Uri installerUrl = new("https://github.com/06luki06/ClassPulse/releases/download/v1.2.0/ClassPulse_Setup_1.2.0+abc1234.exe");
            _updateCheckService.NextUpdate = new UpdateInfo("1.2.0", releaseUrl, installerUrl, null, "ClassPulse_Setup_1.2.0+abc1234.exe");
            _updateCheckService.NextDownloadPath = @"C:\Temp\ClassPulse_Setup_1.2.0+abc1234.exe";

            bool shutdownRequested = false;
            _viewModel.ShutdownRequested += () => shutdownRequested = true;

            await _viewModel.InitializeAsync();
            await _viewModel.InstallUpdateCommand.ExecuteAsync(null);

            Assert.Multiple(() =>
            {
                Assert.That(shutdownRequested, Is.True);
                Assert.That(_updateCheckService.LaunchedInstallers, Has.Count.EqualTo(1));
                Assert.That(_updateCheckService.LaunchedInstallers[0], Is.EqualTo(@"C:\Temp\ClassPulse_Setup_1.2.0+abc1234.exe"));
                Assert.That(_viewModel.UpdateDownloadFailed, Is.False);
                Assert.That(_viewModel.IsDownloadingUpdate, Is.False);
            });
        }

        [Test]
        public async Task InstallUpdateCommand_WhenDownloadFails_ShowsFailureStateAndFallback()
        {
            Uri releaseUrl = new("https://github.com/06luki06/ClassPulse/releases/tag/v1.2.0");
            Uri installerUrl = new("https://github.com/06luki06/ClassPulse/releases/download/v1.2.0/ClassPulse_Setup_1.2.0+abc1234.exe");
            _updateCheckService.NextUpdate = new UpdateInfo("1.2.0", releaseUrl, installerUrl, null, "ClassPulse_Setup_1.2.0+abc1234.exe");
            _updateCheckService.NextDownloadPath = null;

            bool shutdownRequested = false;
            _viewModel.ShutdownRequested += () => shutdownRequested = true;

            await _viewModel.InitializeAsync();
            await _viewModel.InstallUpdateCommand.ExecuteAsync(null);

            Assert.Multiple(() =>
            {
                Assert.That(shutdownRequested, Is.False);
                Assert.That(_viewModel.UpdateDownloadFailed, Is.True);
                Assert.That(_viewModel.UpdateBannerText, Is.EqualTo(Resources.Resources.UpdateBanner_DownloadFailed));
                Assert.That(_updateCheckService.LaunchedInstallers, Is.Empty);
            });
        }

        [Test]
        public async Task InstallUpdateCommand_WhenNoInstallerAsset_OpensReleasePageFallback()
        {
            Uri releaseUrl = new("https://github.com/06luki06/ClassPulse/releases/tag/v1.2.0");
            _updateCheckService.NextUpdate = new UpdateInfo("1.2.0", releaseUrl);

            await _viewModel.InitializeAsync();
            await _viewModel.InstallUpdateCommand.ExecuteAsync(null);

            Assert.Multiple(() =>
            {
                Assert.That(_updateCheckService.OpenedReleaseUrls, Is.EqualTo(new[] { releaseUrl }));
                Assert.That(_updateCheckService.DownloadedUpdates, Is.Empty);
            });
        }

        private ClassDetailViewModel CreateClassPage()
        {
            return new ClassDetailViewModel(_schoolClass, _classService, _dialogService, _assessmentService, _navigationService);
        }
    }
}
