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
        private MainWindowViewModel _viewModel;
        private SchoolClass _schoolClass;

        [SetUp]
        public async Task SetUp()
        {
            _classService = new ClassServiceStub();
            _assessmentService = new AssessmentServiceStub();
            _dialogService = new DialogServiceStub();
            _navigationService = new NavigationServiceStub();

            string settingsFilePath = Path.Combine(Path.GetTempPath(), $"settings_test_{Guid.NewGuid()}.json");
            HomeViewModel homeViewModel = new(_classService, _dialogService, _assessmentService, _navigationService);
            _viewModel = new MainWindowViewModel(homeViewModel, new SettingsService(settingsFilePath), new ThemeServiceStub(), _navigationService, _dialogService);

            _schoolClass = await _classService.CreateClassAsync("1A", "2025/2026");
            await _classService.AddStudentToSchoolClassAsync(_schoolClass.Id, "Max", "Mustermann");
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
                MainWindowViewModel viewModel = new(homeViewModel, settingsService, new ThemeServiceStub(), _navigationService, _dialogService);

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

        private ClassDetailViewModel CreateClassPage()
        {
            return new ClassDetailViewModel(_schoolClass, _classService, _dialogService, _assessmentService, _navigationService);
        }
    }
}
