using At.luki0606.ClassPulse.Data.Entities;
using At.luki0606.ClassPulse.Services;
using At.luki0606.ClassPulse.Tests.Stubs;
using At.luki0606.ClassPulse.ViewModels;
using At.luki0606.ClassPulse.ViewModels.Dialogs;
using System.Reflection;

namespace At.luki0606.ClassPulse.Tests.ViewModels
{
    [TestFixture]
    internal sealed class ClassDetailViewModelTests
    {
        private ClassServiceStub _classService;
        private AssessmentServiceStub _assessmentService;
        private DialogServiceStub _dialogService;
        private NavigationServiceStub _navigationService;
        private SchoolClass _testClass;

        [SetUp]
        public async Task Setup()
        {
            _classService = new ClassServiceStub();
            _assessmentService = new AssessmentServiceStub();
            _dialogService = new DialogServiceStub();
            _navigationService = new NavigationServiceStub();

            _testClass = await _classService.CreateClassAsync("1A", "2025/2026");
        }

        [Test]
        public void ClassTitle_ShouldReturnFormattedString()
        {
            ClassDetailViewModel vm = new(_testClass, _classService, _dialogService, _assessmentService, _navigationService);

            Assert.That(vm.ClassTitle, Is.EqualTo("1A / 2025/2026"));
        }

        [Test]
        public async Task LoadDataAsync_ShouldPopulateSubjectsAndStudentRows()
        {
            await _classService.CreateSubjectAsync("Mathematics", "M");
            await _classService.AddStudentToSchoolClassAsync(_testClass.Id, "Max", "Mustermann");

            ClassDetailViewModel vm = new(_testClass, _classService, _dialogService, _assessmentService, _navigationService);

            await vm.LoadDataAsync();

            Assert.That(vm.Subjects, Is.Not.Empty);
            Assert.That(vm.StudentRows, Is.Not.Empty);
            Assert.That(vm.StudentRows[0].FullName, Is.EqualTo("Max Mustermann"));
            Assert.That(vm.StudentRows[0].SubjectGradesList, Is.Not.Empty);
            Assert.That(vm.StudentRows[0].SubjectGradesList[0].ShortName, Is.EqualTo("M"));
        }

        [Test]
        public async Task AddSubjectAsync_WhenConfirmed_ShouldCreateSubjectAndReload()
        {
            InputDialogViewModel dialogResultVm = new(
                "TestTitle",
                "TestMessage",
                [
                    new InputField(Resources.Resources.Label_SubjectName, "Physics", "Physics"),
                    new InputField(Resources.Resources.Label_ShortName, "PH", "PH")
                ]
            );

            _dialogService.NextInputResult = new InputDialogResult(true, dialogResultVm);

            ClassDetailViewModel vm = new(_testClass, _classService, _dialogService, _assessmentService, _navigationService);

            await vm.AddSubjectCommand.ExecuteAsync(null);

            List<Subject> subjects = await _classService.GetAllSubjectsAsync();
            Assert.That(subjects, Has.Count.EqualTo(1));
            Assert.That(subjects[0].Name, Is.EqualTo("Physics"));
            Assert.That(subjects[0].Code, Is.EqualTo("PH"));
            Assert.That(vm.Subjects, Has.Count.EqualTo(1));
        }

        [Test]
        public async Task AddStudentAsync_WhenConfirmed_ShouldAddStudentAndReload()
        {
            InputDialogViewModel dialogResultVm = new(
                "TestTitle",
                "TestMessage",
                [
                    new InputField(Resources.Resources.Label_FirstName, "Erika", "Erika"),
                    new InputField(Resources.Resources.Label_LastName, "Mustermann", "Mustermann")
                ]
            );

            _dialogService.NextInputResult = new InputDialogResult(true, dialogResultVm);

            ClassDetailViewModel vm = new(_testClass, _classService, _dialogService, _assessmentService, _navigationService);

            await vm.AddStudentCommand.ExecuteAsync(null);

            List<Student> students = await _classService.GetStudentsByClassIdAsync(_testClass.Id);
            Assert.That(students, Has.Count.EqualTo(1));
            Assert.That(students[0].FirstName, Is.EqualTo("Erika"));
            Assert.That(vm.StudentRows, Has.Count.EqualTo(1));
        }

        [Test]
        public async Task AddAssessmentAsync_WhenConfirmed_ShouldCreateAssessmentAndReload()
        {
            Subject subject = await _classService.CreateSubjectAsync("Mathematics", "M");
            Student student = await _classService.AddStudentToSchoolClassAsync(_testClass.Id, "Max", "Mustermann");

            _assessmentService.RegisterStudentToClass(student.Id, _testClass.Id);

            ClassDetailViewModel vm = new(_testClass, _classService, _dialogService, _assessmentService, _navigationService);
            await vm.LoadDataAsync();

            List<InputField> fields =
            [
                new InputField(Resources.Resources.Label_Subject, "Placeholder", "M - Mathematics"),
                new InputField(Resources.Resources.Label_Titel, "Placeholder", "Test 1"),
                new InputField(Resources.Resources.Label_Weight, "1", "2")
            ];
            InputDialogViewModel dialogResultVm = new("TestTitle", "TestMessage", fields);
            _dialogService.NextInputResult = new InputDialogResult(true, dialogResultVm);

            await vm.AddAssessmentCommand.ExecuteAsync(null);

            List<Assessment> assessments = await _assessmentService.GetAssessmentsByTitleAndSubjectAsync(_testClass.Id, subject.Id, "Test 1");
            Assert.That(assessments, Is.Not.Empty);
            Assert.That(assessments[0].Title, Is.EqualTo("Test 1"));
            Assert.That(assessments[0].Weight, Is.EqualTo(2));
        }

        [TestCase("1", 1.0)]
        [TestCase("0,5", 0.5)]
        [TestCase(" 1,5 ", 1.5)]
        [SetCulture("de")]
        public async Task AddAssessmentAsync_WithValidWeightUnderGerman_CreatesAssessmentWithoutMessage(string weightInput, double expectedWeight)
        {
            await AssertValidWeightCreatedAsync(weightInput, expectedWeight);
        }

        [TestCase("1", 1.0)]
        [TestCase("0.5", 0.5)]
        [SetCulture("en")]
        public async Task AddAssessmentAsync_WithValidWeightUnderEnglish_CreatesAssessmentWithoutMessage(string weightInput, double expectedWeight)
        {
            await AssertValidWeightCreatedAsync(weightInput, expectedWeight);
        }

        [TestCase("0.5")]
        [TestCase("1.000")]
        [TestCase("0")]
        [TestCase("0,0")]
        [TestCase("-1")]
        [TestCase("-0,5")]
        [TestCase("abc")]
        [TestCase("")]
        [TestCase("   ")]
        [TestCase("NaN")]
        [TestCase("1e999")]
        [TestCase("∞")]
        [SetCulture("de")]
        public async Task AddAssessmentAsync_WithInvalidWeightUnderGerman_CreatesNothingAndReportsProblem(string weightInput)
        {
            await AssertInvalidWeightRejectedAsync(weightInput);
        }

        [TestCase("0,5")]
        [TestCase("1,000")]
        [TestCase("0")]
        [TestCase("-1")]
        [TestCase("abc")]
        [TestCase("Infinity")]
        [SetCulture("en")]
        public async Task AddAssessmentAsync_WithInvalidWeightUnderEnglish_CreatesNothingAndReportsProblem(string weightInput)
        {
            await AssertInvalidWeightRejectedAsync(weightInput);
        }

        private async Task AssertValidWeightCreatedAsync(string weightInput, double expectedWeight)
        {
            List<Assessment> assessments = await AddAssessmentWithWeightAsync(weightInput);

            Assert.That(assessments, Has.Count.EqualTo(1));
            Assert.That(assessments[0].Weight, Is.EqualTo(expectedWeight));
            Assert.That(_dialogService.ShownMessages, Is.Empty);
        }

        private async Task AssertInvalidWeightRejectedAsync(string weightInput)
        {
            List<Assessment> assessments = await AddAssessmentWithWeightAsync(weightInput);

            Assert.That(assessments, Is.Empty);
            AssertInvalidWeightWasReported();
        }

        [Test]
        public async Task AddAssessmentAsync_WhenCancelledWithInvalidWeight_ShowsNoMessage()
        {
            List<Assessment> assessments = await AddAssessmentWithWeightAsync("abc", isConfirmed: false);

            Assert.That(assessments, Is.Empty);
            Assert.That(_dialogService.ShownMessages, Is.Empty);
        }

        private async Task<List<Assessment>> AddAssessmentWithWeightAsync(string weightInput, bool isConfirmed = true)
        {
            Subject subject = await _classService.CreateSubjectAsync("Mathematics", "M");
            Student student = await _classService.AddStudentToSchoolClassAsync(_testClass.Id, "Max", "Mustermann");
            _assessmentService.RegisterStudentToClass(student.Id, _testClass.Id);

            ClassDetailViewModel vm = new(_testClass, _classService, _dialogService, _assessmentService, _navigationService);
            await vm.LoadDataAsync();

            List<InputField> fields =
            [
                new InputField(Resources.Resources.Label_Subject, "Placeholder", "M - Mathematics"),
                new InputField(Resources.Resources.Label_Titel, "Placeholder", "Test 1"),
                new InputField(Resources.Resources.Label_Weight, "1", weightInput)
            ];
            InputDialogViewModel dialogResultVm = new("TestTitle", "TestMessage", fields);
            _dialogService.NextInputResult = new InputDialogResult(isConfirmed, dialogResultVm);

            await vm.AddAssessmentCommand.ExecuteAsync(null);

            return await _assessmentService.GetAssessmentsByTitleAndSubjectAsync(_testClass.Id, subject.Id, "Test 1");
        }

        private void AssertInvalidWeightWasReported()
        {
            Assert.That(_dialogService.ShownMessages, Has.Count.EqualTo(1));
            Assert.That(_dialogService.ShownMessages[0].Title, Is.EqualTo(Resources.Resources.Dialog_InvalidInput_Title));
            Assert.That(_dialogService.ShownMessages[0].Message, Is.EqualTo(Resources.Resources.Dialog_InvalidWeight_Message));
        }

        [Test]
        public async Task RemoveStudentCommand_RemovesStudent()
        {
            ClassDetailViewModel vm = new(_testClass, _classService, _dialogService, _assessmentService, _navigationService);
            await _classService.AddStudentToSchoolClassAsync(_testClass.Id, "Test", "User");
            await vm.LoadDataAsync();

            Assert.That(vm.StudentRows, Has.Count.EqualTo(1));

            StudentMatrixRow student = vm.StudentRows[0];
            _dialogService.NextConfirmationResult = true;

            await vm.RemoveStudentCommand.ExecuteAsync(student);
            Assert.That(vm.StudentRows, Has.Count.EqualTo(0));
            Assert.That(await _classService.GetStudentsByClassIdAsync(_testClass.Id), Is.Empty);
        }

        [Test]
        public async Task RemoveStudentCommand_AsksForConfirmationNamingThePupil()
        {
            ClassDetailViewModel vm = new(_testClass, _classService, _dialogService, _assessmentService, _navigationService);
            await _classService.AddStudentToSchoolClassAsync(_testClass.Id, "Max", "Mustermann");
            await vm.LoadDataAsync();
            _dialogService.NextConfirmationResult = true;

            await vm.RemoveStudentCommand.ExecuteAsync(vm.StudentRows[0]);

            Assert.That(_dialogService.ShownConfirmations, Has.Count.EqualTo(1));
            Assert.That(_dialogService.ShownConfirmations[0].Title, Is.EqualTo(Resources.Resources.Dialog_RemovePupil_Title));
            Assert.That(_dialogService.ShownConfirmations[0].Message, Does.Contain("Max Mustermann"));
            Assert.That(_dialogService.ShownConfirmations[0].ConfirmLabel, Is.EqualTo(Resources.Resources.Label_Delete));
        }

        [Test]
        public async Task RemoveStudentCommand_WhenCanceled_DeletesNothing()
        {
            ClassDetailViewModel vm = new(_testClass, _classService, _dialogService, _assessmentService, _navigationService);
            await _classService.AddStudentToSchoolClassAsync(_testClass.Id, "Max", "Mustermann");
            await vm.LoadDataAsync();
            _dialogService.NextConfirmationResult = false;

            await vm.RemoveStudentCommand.ExecuteAsync(vm.StudentRows[0]);

            Assert.That(vm.StudentRows, Has.Count.EqualTo(1));
            Assert.That(await _classService.GetStudentsByClassIdAsync(_testClass.Id), Has.Count.EqualTo(1));
        }

        [Test]
        public async Task EditStudentNotes_WhenConfirmed_ShouldUpdateNotesAndReload()
        {
            Student student = await _classService.AddStudentToSchoolClassAsync(_testClass.Id, "Max", "Mustermann", "Alte Notiz");
            ClassDetailViewModel vm = new(_testClass, _classService, _dialogService, _assessmentService, _navigationService);
            await vm.LoadDataAsync();

            StudentMatrixRow row = vm.StudentRows.First(r => r.Id == student.Id);

            InputDialogViewModel dialogResultVm = new(
                "Title",
                "Message",
                [
                    new InputField(Resources.Resources.Label_Notes, "Placeholder", "Neue Notiz", isMultiline: true)
                ]
            );

            _dialogService.NextInputResult = new InputDialogResult(true, dialogResultVm);

            await vm.EditStudentNotesCommand.ExecuteAsync(row);

            Student? updatedStudent = await _classService.GetStudentDetailsAsync(student.Id);
            Assert.That(updatedStudent, Is.Not.Null);
            Assert.That(updatedStudent!.GeneralNotes, Is.EqualTo("Neue Notiz"));
            Assert.That(vm.StudentRows.First(r => r.Id == student.Id).GeneralNotes, Is.EqualTo("Neue Notiz"));
        }

        [Test]
        public async Task LoadDataAsync_WithUngradedResult_ExcludesItFromAverageAndShowsUngradedCount()
        {
            Subject subject = await _classService.CreateSubjectAsync("Mathematics", "M");
            Student student = await _classService.AddStudentToSchoolClassAsync(_testClass.Id, "Max", "Mustermann");
            FieldInfo? field = typeof(Student).GetField("_assessments", BindingFlags.NonPublic | BindingFlags.Instance);
            List<Assessment> assessments = (List<Assessment>)field!.GetValue(student)!;
            assessments.Add(new Assessment("Test 1", DateTime.Now, 2.0, student.Id, subject.Id));
            assessments.Add(Assessment.CreateUngraded("Test 2", DateTime.Now, student.Id, subject.Id));
            ClassDetailViewModel vm = new(_testClass, _classService, _dialogService, _assessmentService, _navigationService);

            await vm.LoadDataAsync();

            SubjectGradeDto cell = vm.StudentRows[0].SubjectGradesList[0];
            string expectedAverage = 2.0.ToString("0.0", System.Globalization.CultureInfo.CurrentCulture);
            Assert.That(cell.Grade, Is.EqualTo(expectedAverage));
            Assert.That(vm.StudentRows[0].OverallAverage, Is.EqualTo(expectedAverage));
            Assert.That(cell.HasUngraded, Is.True);
            Assert.That(cell.UngradedCount, Is.EqualTo(1));
            Assert.That(cell.UngradedText, Does.Contain("1"));
        }

        [Test]
        public void SubjectGradeDto_WithoutUngradedResults_HasNoUngraded()
        {
            SubjectGradeDto cell = new("M", "2.0");

            Assert.That(cell.HasUngraded, Is.False);
            Assert.That(cell.UngradedCount, Is.Zero);
        }

        [Test]
        public async Task Constructor_DoesNotLoadData()
        {
            await _classService.CreateSubjectAsync("Mathematics", "M");
            await _classService.AddStudentToSchoolClassAsync(_testClass.Id, "Max", "Mustermann");

            ClassDetailViewModel vm = new(_testClass, _classService, _dialogService, _assessmentService, _navigationService);

            Assert.That(vm.Subjects, Is.Empty);
            Assert.That(vm.StudentRows, Is.Empty);
        }

        [Test]
        public async Task LoadDataAsync_WhenLoadsOverlap_DoesNotAddRowsTwice()
        {
            await _classService.CreateSubjectAsync("Mathematics", "M");
            await _classService.AddStudentToSchoolClassAsync(_testClass.Id, "Max", "Mustermann");
            ClassDetailViewModel vm = new(_testClass, _classService, _dialogService, _assessmentService, _navigationService);
            _classService.HoldReads = true;

            Task firstLoad = vm.LoadDataAsync();
            Task secondLoad = vm.LoadDataAsync();
            _classService.ReleaseHeldReads();
            await Task.WhenAll(firstLoad, secondLoad);

            Assert.That(vm.Subjects, Has.Count.EqualTo(1));
            Assert.That(vm.StudentRows, Has.Count.EqualTo(1));
        }

        [Test]
        public async Task LoadDataAsync_AfterFailedLoad_StillLoads()
        {
            await _classService.AddStudentToSchoolClassAsync(_testClass.Id, "Max", "Mustermann");
            ClassDetailViewModel vm = new(_testClass, _classService, _dialogService, _assessmentService, _navigationService);
            _classService.ReadException = new InvalidOperationException("Datenbank nicht erreichbar");
            Task failedLoad = vm.LoadDataAsync();

            _classService.ReadException = null;
            await vm.LoadDataAsync();

            await Assert.ThatAsync(async () => await failedLoad, Throws.InvalidOperationException);
            Assert.That(vm.StudentRows, Has.Count.EqualTo(1));
        }

        [Test]
        public void BackToHomeCommand_NavigatesToHome()
        {
            ClassDetailViewModel vm = new(_testClass, _classService, _dialogService, _assessmentService, _navigationService);

            vm.BackToHomeCommand.Execute(null);

            Assert.That(_navigationService.HomeNavigationCount, Is.EqualTo(1));
        }

        [Test]
        public async Task SelectStudentCommand_NavigatesToStudentPageOfThatStudent()
        {
            Student student = await _classService.AddStudentToSchoolClassAsync(_testClass.Id, "Max", "Mustermann");
            ClassDetailViewModel vm = new(_testClass, _classService, _dialogService, _assessmentService, _navigationService);
            await vm.LoadDataAsync();

            await vm.SelectStudentCommand.ExecuteAsync(vm.StudentRows[0]);

            Assert.That(_navigationService.StudentDetailNavigations, Has.Count.EqualTo(1));
            Assert.That(_navigationService.StudentDetailNavigations[0].StudentId, Is.EqualTo(student.Id));
        }

        [TestCase("", "Mustermann")]
        [TestCase("   ", "Mustermann")]
        [TestCase("Max", "")]
        [TestCase("Max", "   ")]
        public async Task AddStudentCommand_WithBlankFields_CreatesNothingAndReportsProblem(string firstName, string lastName)
        {
            ClassDetailViewModel vm = new(_testClass, _classService, _dialogService, _assessmentService, _navigationService);
            await vm.LoadDataAsync();

            _dialogService.NextInputResult = new InputDialogResult(
                IsConfirmed: true,
                ViewModel: new InputDialogViewModel("Title", "Message",
                [
                    new InputField(Resources.Resources.Label_FirstName, "", firstName),
                    new InputField(Resources.Resources.Label_LastName, "", lastName)
                ])
            );

            await vm.AddStudentCommand.ExecuteAsync(null);

            Assert.That(await _classService.GetStudentsByClassIdAsync(_testClass.Id), Is.Empty);
            AssertRequiredFieldsWereReported();
        }

        [TestCase("")]
        [TestCase("   ")]
        public async Task AddAssessmentCommand_WithBlankTitle_CreatesNothingAndReportsProblem(string title)
        {
            Subject subject = await _classService.CreateSubjectAsync("Mathematics", "M");
            Student student = await _classService.AddStudentToSchoolClassAsync(_testClass.Id, "Max", "Mustermann");
            _assessmentService.RegisterStudentToClass(student.Id, _testClass.Id);

            ClassDetailViewModel vm = new(_testClass, _classService, _dialogService, _assessmentService, _navigationService);
            await vm.LoadDataAsync();

            _dialogService.NextInputResult = new InputDialogResult(
                IsConfirmed: true,
                ViewModel: new InputDialogViewModel("Title", "Message",
                [
                    new InputField(Resources.Resources.Label_Subject, "", "M - Mathematics"),
                    new InputField(Resources.Resources.Label_Titel, "", title),
                    new InputField(Resources.Resources.Label_Weight, "1", "1")
                ])
            );

            await vm.AddAssessmentCommand.ExecuteAsync(null);

            Assert.That(await _assessmentService.GetAssessmentsByTitleAndSubjectAsync(_testClass.Id, subject.Id, title), Is.Empty);
            AssertRequiredFieldsWereReported();
        }

        [TestCase("", "M")]
        [TestCase("   ", "M")]
        [TestCase("Mathematics", "")]
        [TestCase("Mathematics", "   ")]
        public async Task AddSubjectCommand_WithBlankFields_CreatesNothingAndReportsProblem(string subjectName, string shortName)
        {
            ClassDetailViewModel vm = new(_testClass, _classService, _dialogService, _assessmentService, _navigationService);
            await vm.LoadDataAsync();

            _dialogService.NextInputResult = new InputDialogResult(
                IsConfirmed: true,
                ViewModel: new InputDialogViewModel("Title", "Message",
                [
                    new InputField(Resources.Resources.Label_SubjectName, "", subjectName),
                    new InputField(Resources.Resources.Label_ShortName, "", shortName)
                ])
            );

            await vm.AddSubjectCommand.ExecuteAsync(null);

            Assert.That(await _classService.GetAllSubjectsAsync(), Is.Empty);
            AssertRequiredFieldsWereReported();
        }

        private void AssertRequiredFieldsWereReported()
        {
            Assert.That(_dialogService.ShownMessages, Has.Count.EqualTo(1));
            Assert.That(_dialogService.ShownMessages[0].Title, Is.EqualTo(Resources.Resources.Dialog_InvalidInput_Title));
            Assert.That(_dialogService.ShownMessages[0].Message, Is.EqualTo(Resources.Resources.Dialog_RequiredFields_Message));
        }

        [TestCase("en", "John", "Doe")]
        [TestCase("de", "Max", "Mustermann")]
        public async Task AddStudentCommand_UsesLocalizedNamePlaceholders(string cultureName, string expectedFirstName, string expectedLastName)
        {
            System.Globalization.CultureInfo? previousCulture = Resources.Resources.Culture;
            Resources.Resources.Culture = new System.Globalization.CultureInfo(cultureName);
            try
            {
                ClassDetailViewModel vm = new(_testClass, _classService, _dialogService, _assessmentService, _navigationService);

                await vm.AddStudentCommand.ExecuteAsync(null);

                Assert.That(_dialogService.ShownInputDialogs, Has.Count.EqualTo(1));
                IReadOnlyList<InputField> fields = _dialogService.ShownInputDialogs[0].Fields;
                Assert.That(fields, Has.Count.EqualTo(2));
                Assert.That(fields[0].Placeholder, Is.EqualTo(expectedFirstName));
                Assert.That(fields[1].Placeholder, Is.EqualTo(expectedLastName));
            }
            finally
            {
                Resources.Resources.Culture = previousCulture;
            }
        }

        [TestCase("en")]
        [TestCase("de")]
        public async Task AddSubjectCommand_UsesLocalizedShortNamePlaceholder(string cultureName)
        {
            System.Globalization.CultureInfo? previousCulture = Resources.Resources.Culture;
            Resources.Resources.Culture = new System.Globalization.CultureInfo(cultureName);
            try
            {
                ClassDetailViewModel vm = new(_testClass, _classService, _dialogService, _assessmentService, _navigationService);

                await vm.AddSubjectCommand.ExecuteAsync(null);

                Assert.That(_dialogService.ShownInputDialogs, Has.Count.EqualTo(1));
                IReadOnlyList<InputField> fields = _dialogService.ShownInputDialogs[0].Fields;
                Assert.That(fields, Has.Count.EqualTo(2));
                Assert.That(fields[1].Placeholder, Is.EqualTo(Resources.Resources.Dialog_NewSubject_ShortNamePlaceholder));
            }
            finally
            {
                Resources.Resources.Culture = previousCulture;
            }
        }

        [Test]
        public async Task AddAssessmentCommand_WhenNoSubjectsExist_ReportsProblem()
        {
            ClassDetailViewModel vm = new(_testClass, _classService, _dialogService, _assessmentService, _navigationService);

            await vm.AddAssessmentCommand.ExecuteAsync(null);

            Assert.That(_dialogService.ShownMessages, Has.Count.EqualTo(1));
            Assert.That(_dialogService.ShownMessages[0].Title, Is.EqualTo(Resources.Resources.Dialog_InvalidInput_Title));
        }

        [Test]
        public async Task AddAssessmentCommand_WithSeparatorInSubjectShortName_MatchesExactSubject()
        {
            await _classService.CreateSubjectAsync("Mathematics", "M");
            Subject secondSubject = await _classService.CreateSubjectAsync("Physics", "PH - Lab");
            Student student = await _classService.AddStudentToSchoolClassAsync(_testClass.Id, "Max", "Mustermann");
            _assessmentService.RegisterStudentToClass(student.Id, _testClass.Id);

            ClassDetailViewModel vm = new(_testClass, _classService, _dialogService, _assessmentService, _navigationService);
            await vm.LoadDataAsync();

            List<InputField> fields =
            [
                new InputField(Resources.Resources.Label_Subject, "Placeholder", "PH - LAB - Physics"),
                new InputField(Resources.Resources.Label_Titel, "Placeholder", "Lab 1"),
                new InputField(Resources.Resources.Label_Weight, "1", "1")
            ];
            _dialogService.NextInputResult = new InputDialogResult(true, new InputDialogViewModel("Title", "Message", fields));

            await vm.AddAssessmentCommand.ExecuteAsync(null);

            List<Assessment> assessments = await _assessmentService.GetAssessmentsByTitleAndSubjectAsync(_testClass.Id, secondSubject.Id, "Lab 1");
            Assert.That(assessments, Has.Count.EqualTo(1));
        }
    }
}
