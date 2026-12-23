using At.luki0606.ClassPulse.Data.Entities;
using At.luki0606.ClassPulse.Services;
using At.luki0606.ClassPulse.Tests.Stubs;
using At.luki0606.ClassPulse.ViewModels;

namespace At.luki0606.ClassPulse.Tests.Services
{
    [TestFixture]
    internal sealed class NavigationServiceTests
    {
        private ClassServiceStub _classService;
        private AssessmentServiceStub _assessmentService;
        private DialogServiceStub _dialogService;
        private MainWindowViewModel _mainWindowViewModel;
        private NavigationService _navigationService;

        [SetUp]
        public void Setup()
        {
            _classService = new ClassServiceStub();
            _assessmentService = new AssessmentServiceStub();
            _dialogService = new DialogServiceStub();

            // The main window view model is created after the service, as in the app, so the service must resolve it lazily.
            _navigationService = new NavigationService(() => _mainWindowViewModel);

            string settingsFilePath = Path.Combine(Path.GetTempPath(), $"settings_test_{Guid.NewGuid()}.json");
            HomeViewModel homeViewModel = new(_classService, _dialogService, _assessmentService, _navigationService);
            _mainWindowViewModel = new MainWindowViewModel(homeViewModel, new SettingsService(settingsFilePath), new ThemeServiceStub(), _navigationService, _dialogService, new UpdateCheckServiceStub());
        }

        [Test]
        public void NavigateToSettings_ShowsSettingsPage()
        {
            _navigationService.NavigateToSettings();

            Assert.That(_mainWindowViewModel.CurrentView, Is.InstanceOf<SettingsViewModel>());
        }

        [Test]
        public void NavigateToHome_AfterOtherPage_ShowsHomePage()
        {
            _navigationService.NavigateToSettings();

            _navigationService.NavigateToHome();

            Assert.That(_mainWindowViewModel.CurrentView, Is.SameAs(_mainWindowViewModel.HomeVm));
        }

        [Test]
        public async Task NavigateToClassDetail_ShowsGivenClassPage()
        {
            SchoolClass schoolClass = await _classService.CreateClassAsync("1A", "2025/2026");
            ClassDetailViewModel classDetailViewModel = new(schoolClass, _classService, _dialogService, _assessmentService, _navigationService);

            await _navigationService.NavigateToClassDetailAsync(classDetailViewModel);

            Assert.That(_mainWindowViewModel.CurrentView, Is.SameAs(classDetailViewModel));
        }

        [Test]
        public async Task NavigateToStudentDetail_ShowsGivenStudentPage()
        {
            SchoolClass schoolClass = await _classService.CreateClassAsync("1A", "2025/2026");
            Student student = await _classService.AddStudentToSchoolClassAsync(schoolClass.Id, "Max", "Mustermann");
            ClassDetailViewModel classDetailViewModel = new(schoolClass, _classService, _dialogService, _assessmentService, _navigationService);
            StudentDetailViewModel studentDetailViewModel = new(student.Id, classDetailViewModel, _classService, _assessmentService, _dialogService, _navigationService);

            await _navigationService.NavigateToStudentDetailAsync(studentDetailViewModel);

            Assert.That(_mainWindowViewModel.CurrentView, Is.SameAs(studentDetailViewModel));
        }
    }
}
