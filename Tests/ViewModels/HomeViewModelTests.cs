using At.luki0606.ClassPulse.Data.Entities;
using At.luki0606.ClassPulse.Services;
using At.luki0606.ClassPulse.Tests.Stubs;
using At.luki0606.ClassPulse.ViewModels;
using At.luki0606.ClassPulse.ViewModels.Dialogs;

namespace At.luki0606.ClassPulse.Tests.ViewModels
{
    [TestFixture]
    public class HomeViewModelTests
    {
        private ClassServiceStub _classServiceStub = null!;
        private DialogServiceStub _dialogServiceStub = null!;
        private AssessmentServiceStub _assessmentServiceStub = null!;
        private NavigationServiceStub _navigationServiceStub = null!;
        private HomeViewModel _viewModel = null!;

        [SetUp]
        public void SetUp()
        {
            _classServiceStub = new ClassServiceStub();
            _dialogServiceStub = new DialogServiceStub();
            _assessmentServiceStub = new AssessmentServiceStub();
            _navigationServiceStub = new NavigationServiceStub();

            _viewModel = new HomeViewModel(_classServiceStub, _dialogServiceStub, _assessmentServiceStub, _navigationServiceStub);
        }

        [Test]
        public async Task LoadClassesAsync_ShouldPopulateSchoolClassesCollection()
        {
            await _classServiceStub.CreateClassAsync("1A", "2025/2026");
            await _classServiceStub.CreateClassAsync("2B", "2025/2026");

            await _viewModel.LoadClassesAsync();

            Assert.That(_viewModel.SchoolClasses, Has.Count.EqualTo(2));
            Assert.That(_viewModel.SchoolClasses[0].Name, Is.EqualTo("1A"));
            Assert.That(_viewModel.SchoolClasses[1].Name, Is.EqualTo("2B"));
        }

        [Test]
        public async Task CreateClassAsync_WhenDialogConfirmed_ShouldAddClassToServiceAndCollection()
        {
            _dialogServiceStub.NextInputResult = new InputDialogResult(
                IsConfirmed: true,
                ViewModel: new InputDialogViewModel("Title", "Message",
                [
                    new InputField(Resources.Resources.Label_ClassName, "", "3C"),
                    new InputField(Resources.Resources.Label_SchoolYear, "", "2026/2027")
                ])
            );

            Assert.That(_viewModel.SelectedClass, Is.Null);

            await _viewModel.CreateClassCommand.ExecuteAsync(null);

            Assert.That(_viewModel.SchoolClasses, Has.Count.EqualTo(1));
            Assert.That(_viewModel.SchoolClasses[0].Name, Is.EqualTo("3C"));

            List<SchoolClass> classesInService = await _classServiceStub.GetAllClassesAsync();
            Assert.That(classesInService, Has.Count.EqualTo(1));
            Assert.That(_viewModel.SelectedClass, Is.Not.Null);
        }

        [Test]
        public async Task CreateClassAsync_WhenDialogCanceled_ShouldNotAddClass()
        {
            _dialogServiceStub.NextInputResult = new InputDialogResult(
                IsConfirmed: false,
                ViewModel: new InputDialogViewModel("3C", "2025/2026", [])
            );

            Assert.That(_viewModel.SelectedClass, Is.Null);

            await _viewModel.CreateClassCommand.ExecuteAsync(null);

            Assert.That(_viewModel.SchoolClasses, Is.Empty);
            Assert.That(_viewModel.SelectedClass, Is.Null);
        }

        [Test]
        public async Task DeleteClassAsync_ShouldRemoveSelectedClass()
        {
            SchoolClass createdClass = await _classServiceStub.CreateClassAsync("1A", "2025/2026");
            await _viewModel.LoadClassesAsync();
            _viewModel.SelectedClass = createdClass;
            _dialogServiceStub.NextConfirmationResult = true;

            await _viewModel.DeleteClassCommand.ExecuteAsync(null);

            Assert.That(_viewModel.SchoolClasses, Is.Empty);
            Assert.That(_viewModel.SelectedClass, Is.Null);

            List<SchoolClass> classesInService = await _classServiceStub.GetAllClassesAsync();
            Assert.That(classesInService, Is.Empty);
        }

        [Test]
        public async Task DeleteClassCommand_CanExecute_ShouldDependOnSelectedClass()
        {
            SchoolClass createdClass = await _classServiceStub.CreateClassAsync("1A", "2025/2026");
            await _viewModel.LoadClassesAsync();

            _viewModel.SelectedClass = null;

            Assert.That(_viewModel.DeleteClassCommand.CanExecute(null), Is.False);

            _viewModel.SelectedClass = createdClass;

            Assert.That(_viewModel.DeleteClassCommand.CanExecute(null), Is.True);
        }

        [Test]
        public async Task Constructor_DoesNotLoadClasses()
        {
            await _classServiceStub.CreateClassAsync("1A", "2025/2026");

            _viewModel = new(_classServiceStub, _dialogServiceStub, _assessmentServiceStub, _navigationServiceStub);

            Assert.That(_viewModel.SchoolClasses, Is.Empty);
        }

        [Test]
        public async Task LoadAsync_SelectsFirstEntry_WhenItemsArePresent()
        {
            SchoolClass createdClass = await _classServiceStub.CreateClassAsync("1A", "2025/2026");

            await ((ILoadablePage)_viewModel).LoadAsync();

            Assert.That(_viewModel.SelectedClass, Is.EqualTo(createdClass));
        }

        [Test]
        public async Task LoadClassesAsync_WhenLoadsOverlap_DoesNotAddClassesTwice()
        {
            await _classServiceStub.CreateClassAsync("1A", "2025/2026");
            _classServiceStub.HoldReads = true;

            Task firstLoad = _viewModel.LoadClassesAsync();
            Task secondLoad = _viewModel.LoadClassesAsync();
            _classServiceStub.ReleaseHeldReads();
            await Task.WhenAll(firstLoad, secondLoad);

            Assert.That(_viewModel.SchoolClasses, Has.Count.EqualTo(1));
        }

        [Test]
        public async Task DeleteClassCommand_HasStillASelectedClass_AfterDeletion()
        {
            SchoolClass createdClass1 = await _classServiceStub.CreateClassAsync("1A", "2026/2027");
            SchoolClass createdClass2 = await _classServiceStub.CreateClassAsync("2A", "2026/2027");

            await _viewModel.LoadClassesAsync();

            Assert.That(_viewModel.SelectedClass, Is.EqualTo(createdClass1));
            Assert.That(_viewModel.SchoolClasses, Has.Count.EqualTo(2));
            _dialogServiceStub.NextConfirmationResult = true;

            await _viewModel.DeleteClassCommand.ExecuteAsync(null);

            Assert.That(_viewModel.SchoolClasses, Has.Count.EqualTo(1));
            Assert.That(_viewModel.SelectedClass, Is.EqualTo(createdClass2));
        }

        [Test]
        public async Task DeleteClassCommand_AsksForConfirmationNamingTheClass()
        {
            await _classServiceStub.CreateClassAsync("1A", "2025/2026");
            await _viewModel.LoadClassesAsync();
            _dialogServiceStub.NextConfirmationResult = true;

            await _viewModel.DeleteClassCommand.ExecuteAsync(null);

            Assert.That(_dialogServiceStub.ShownConfirmations, Has.Count.EqualTo(1));
            Assert.That(_dialogServiceStub.ShownConfirmations[0].Title, Is.EqualTo(Resources.Resources.Dialog_DeleteClass_Title));
            Assert.That(_dialogServiceStub.ShownConfirmations[0].Message, Does.Contain("1A (2025/2026)"));
            Assert.That(_dialogServiceStub.ShownConfirmations[0].ConfirmLabel, Is.EqualTo(Resources.Resources.Label_Delete));
        }

        [Test]
        public async Task DeleteClassCommand_WhenCanceled_DeletesNothing()
        {
            SchoolClass createdClass = await _classServiceStub.CreateClassAsync("1A", "2025/2026");
            await _viewModel.LoadClassesAsync();
            _dialogServiceStub.NextConfirmationResult = false;

            await _viewModel.DeleteClassCommand.ExecuteAsync(null);

            Assert.That(_viewModel.SchoolClasses, Is.EqualTo(new[] { createdClass }));
            Assert.That(_viewModel.SelectedClass, Is.EqualTo(createdClass));
            Assert.That(await _classServiceStub.GetAllClassesAsync(), Is.EqualTo(new[] { createdClass }));
        }

        [Test]
        public async Task GoToClassCommand_WithSelectedClass_NavigatesToPageOfThatClass()
        {
            SchoolClass createdClass = await _classServiceStub.CreateClassAsync("1A", "2025/2026");
            await _viewModel.LoadClassesAsync();
            _viewModel.SelectedClass = createdClass;

            await _viewModel.GoToClassCommand.ExecuteAsync(null);

            Assert.That(_navigationServiceStub.ClassDetailNavigations, Has.Count.EqualTo(1));
            Assert.That(_navigationServiceStub.ClassDetailNavigations[0].SelectedClass, Is.EqualTo(createdClass));
        }

        [Test]
        public void GoToSettingsCommand_NavigatesToSettings()
        {
            _viewModel.GoToSettingsCommand.Execute(null);

            Assert.That(_navigationServiceStub.SettingsNavigationCount, Is.EqualTo(1));
        }

        [TestCase("", "2025/2026")]
        [TestCase("   ", "2025/2026")]
        [TestCase("1A", "")]
        [TestCase("1A", "   ")]
        public async Task CreateClassAsync_WithBlankFields_CreatesNothingAndReportsProblem(string className, string schoolYear)
        {
            _dialogServiceStub.NextInputResult = new InputDialogResult(
                IsConfirmed: true,
                ViewModel: new InputDialogViewModel("Title", "Message",
                [
                    new InputField(Resources.Resources.Label_ClassName, "", className),
                    new InputField(Resources.Resources.Label_SchoolYear, "", schoolYear)
                ])
            );

            await _viewModel.CreateClassCommand.ExecuteAsync(null);

            Assert.That(_viewModel.SchoolClasses, Is.Empty);
            Assert.That(await _classServiceStub.GetAllClassesAsync(), Is.Empty);
            Assert.That(_dialogServiceStub.ShownMessages, Has.Count.EqualTo(1));
            Assert.That(_dialogServiceStub.ShownMessages[0].Title, Is.EqualTo(Resources.Resources.Dialog_InvalidInput_Title));
            Assert.That(_dialogServiceStub.ShownMessages[0].Message, Is.EqualTo(Resources.Resources.Dialog_RequiredFields_Message));
        }

        [TestCase("2025")]
        [TestCase("25/26")]
        [TestCase("2025-2026")]
        [TestCase("2025/26")]
        public async Task CreateClassAsync_WithInvalidSchoolYear_CreatesNothingAndReportsProblem(string invalidSchoolYear)
        {
            _dialogServiceStub.NextInputResult = new InputDialogResult(
                IsConfirmed: true,
                ViewModel: new InputDialogViewModel("Title", "Message",
                [
                    new InputField(Resources.Resources.Label_ClassName, "", "1A"),
                    new InputField(Resources.Resources.Label_SchoolYear, "", invalidSchoolYear)
                ])
            );

            await _viewModel.CreateClassCommand.ExecuteAsync(null);

            Assert.That(_viewModel.SchoolClasses, Is.Empty);
            Assert.That(await _classServiceStub.GetAllClassesAsync(), Is.Empty);
            Assert.That(_dialogServiceStub.ShownMessages, Has.Count.EqualTo(1));
            Assert.That(_dialogServiceStub.ShownMessages[0].Title, Is.EqualTo(Resources.Resources.Dialog_InvalidInput_Title));
            Assert.That(_dialogServiceStub.ShownMessages[0].Message, Is.EqualTo(Resources.Resources.Dialog_InvalidSchoolYear_Message));
        }

        [Test]
        public async Task CreateClassAsync_WhenCanceledWithInvalidSchoolYear_ShowsNoMessage()
        {
            _dialogServiceStub.NextInputResult = new InputDialogResult(
                IsConfirmed: false,
                ViewModel: new InputDialogViewModel("Title", "Message",
                [
                    new InputField(Resources.Resources.Label_ClassName, "", "1A"),
                    new InputField(Resources.Resources.Label_SchoolYear, "", "2025")
                ])
            );

            await _viewModel.CreateClassCommand.ExecuteAsync(null);

            Assert.That(_viewModel.SchoolClasses, Is.Empty);
            Assert.That(_dialogServiceStub.ShownMessages, Is.Empty);
        }

        [Test]
        public async Task LoadClassesAsync_WhenListBecomesEmpty_ClearsSelectedClass()
        {
            SchoolClass createdClass = await _classServiceStub.CreateClassAsync("1A", "2025/2026");
            await _viewModel.LoadClassesAsync();
            Assert.That(_viewModel.SelectedClass, Is.EqualTo(createdClass));

            await _classServiceStub.DeleteClassAsync(createdClass.Id);
            await _viewModel.LoadClassesAsync();

            Assert.That(_viewModel.SchoolClasses, Is.Empty);
            Assert.That(_viewModel.SelectedClass, Is.Null);
        }
    }
}
