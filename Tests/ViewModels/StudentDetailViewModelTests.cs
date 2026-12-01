using At.luki0606.ClassPulse.Data.Entities;
using At.luki0606.ClassPulse.Tests.Stubs;
using At.luki0606.ClassPulse.ViewModels;
using System.Reflection;

namespace At.luki0606.ClassPulse.Tests.ViewModels
{
    [TestFixture]
    internal sealed class StudentDetailViewModelTests
    {
        private ClassServiceStub _classService;
        private AssessmentServiceStub _assessmentService;
        private ClassDetailViewModel _dummyParentVm;
        private DialogServiceStub _dialogServiceStub;
        private NavigationServiceStub _navigationServiceStub;
        private SchoolClass _testClass;
        private Student _testStudent;
        private Subject _testSubject;

        [SetUp]
        public async Task Setup()
        {
            _classService = new ClassServiceStub();
            _assessmentService = new AssessmentServiceStub();

            _testClass = await _classService.CreateClassAsync("1A", "2025/2026");
            _dialogServiceStub = new DialogServiceStub();
            _navigationServiceStub = new NavigationServiceStub();
            _dummyParentVm = new ClassDetailViewModel(_testClass, _classService, _dialogServiceStub, _assessmentService, _navigationServiceStub);

            _testSubject = await _classService.CreateSubjectAsync("Mathematics", "M");
            _testStudent = await _classService.AddStudentToSchoolClassAsync(_testClass.Id, "Max", "Mustermann");

            _assessmentService.RegisterStudentToClass(_testStudent.Id, _testClass.Id);
        }

        [Test]
        public async Task Constructor_ShouldLoadStudentDataAndPopulateSubjectGroups()
        {
            Assessment assessment = new(
                    title: "Test 1",
                    date: DateTime.Now,
                    grade: 2.0,
                    studentId: _testStudent.Id,
                    subjectId: _testSubject.Id,
                    weight: 1
                );

            FieldInfo? field = typeof(Student).GetField("_assessments", BindingFlags.NonPublic | BindingFlags.Instance);
            List<Assessment> list = (List<Assessment>)field!.GetValue(_testStudent)!;
            list.Add(assessment);

            StudentDetailViewModel vm = new(_testStudent.Id, _dummyParentVm, _classService, _assessmentService, _dialogServiceStub, _navigationServiceStub);
            await Task.Delay(50);

            Assert.That(vm.StudentId, Is.EqualTo(_testStudent.Id));
            Assert.That(vm.StudentName, Is.EqualTo("Max Mustermann"));
            Assert.That(vm.CurrentStudent, Is.Not.Null);
            Assert.That(vm.SubjectGroups, Is.Not.Empty);
            Assert.That(vm.SubjectGroups[0].SubjectName, Is.EqualTo("Mathematics"));
            Assert.That(vm.SubjectGroups[0].SubjectCode, Is.EqualTo("M"));
            string expectedAverage = 2.0.ToString("0.0", System.Globalization.CultureInfo.CurrentCulture);
            Assert.That(vm.SubjectGroups[0].Average, Is.EqualTo(expectedAverage));
        }

        [Test]
        public async Task LoadStudentData_WhenStudentNotFound_ShouldHandleGracefully()
        {
            Guid nonExistentId = Guid.NewGuid();

            StudentDetailViewModel vm = new(nonExistentId, _dummyParentVm, _classService, _assessmentService, _dialogServiceStub, _navigationServiceStub);
            await Task.Delay(50);

            Assert.That(vm.CurrentStudent, Is.Null);
            Assert.That(vm.StudentName, Is.EqualTo(string.Empty));
            Assert.That(vm.SubjectGroups, Is.Empty);
        }

        [Test]
        public async Task SubjectGroups_ShouldReflectPerformanceDropWarning()
        {
            List<Assessment> assessments =
            [
                new("T1", DateTime.Now.AddDays(-3), 1.0, _testStudent.Id, _testSubject.Id, 1),
                new("T2", DateTime.Now.AddDays(-2), 1.0, _testStudent.Id, _testSubject.Id, 1),
                new("T3", DateTime.Now.AddDays(-1), 5.0, _testStudent.Id, _testSubject.Id, 1) // Performance Drop
            ];

            FieldInfo? field = typeof(Student).GetField("_assessments", BindingFlags.NonPublic | BindingFlags.Instance);
            List<Assessment> list = (List<Assessment>)field!.GetValue(_testStudent)!;
            list.AddRange(assessments);

            StudentDetailViewModel vm = new(_testStudent.Id, _dummyParentVm, _classService, _assessmentService, _dialogServiceStub, _navigationServiceStub);
            await Task.Delay(50);

            Assert.That(vm.SubjectGroups, Is.Not.Empty);
            Assert.That(vm.SubjectGroups[0].Assessments, Has.Count.EqualTo(3));
        }

        [Test]
        public async Task BackToClassDetailCommand_ReloadsParentAndNavigatesToIt()
        {
            StudentDetailViewModel vm = new(_testStudent.Id, _dummyParentVm, _classService, _assessmentService, _dialogServiceStub, _navigationServiceStub);
            await Task.Delay(50);
            await _classService.AddStudentToSchoolClassAsync(_testClass.Id, "Erika", "Musterfrau");

            await vm.BackToClassDetailCommand.ExecuteAsync(null);

            Assert.That(_navigationServiceStub.ClassDetailNavigations, Is.EqualTo(new[] { _dummyParentVm }));
            Assert.That(_dummyParentVm.StudentRows, Has.Count.EqualTo(2));
        }

        [Test]
        public async Task EditAssessmentGradeCommand_ShowsEditorForThatAssessment()
        {
            Assessment assessment = AddAssessmentToTestStudent("Test 1");
            StudentDetailViewModel vm = new(_testStudent.Id, _dummyParentVm, _classService, _assessmentService, _dialogServiceStub, _navigationServiceStub);
            await Task.Delay(50);

            await vm.EditAssessmentGradeCommand.ExecuteAsync(assessment);

            Assert.That(_dialogServiceStub.ShownGradeEditors, Has.Count.EqualTo(1));
            Assert.That(_dialogServiceStub.ShownGradeEditors[0].Title, Is.EqualTo("Test 1"));
            Assert.That(_dialogServiceStub.ShownGradeEditors[0].GradeEntries.Select(e => e.AssessmentId), Is.EqualTo(new[] { assessment.Id }));
        }

        [Test]
        public async Task EditAssessmentGradeCommand_WhenConfirmed_ReloadsStudentData()
        {
            Assessment assessment = AddAssessmentToTestStudent("Test 1");
            StudentDetailViewModel vm = new(_testStudent.Id, _dummyParentVm, _classService, _assessmentService, _dialogServiceStub, _navigationServiceStub);
            await Task.Delay(50);
            AddAssessmentToTestStudent("Test 2");
            _dialogServiceStub.NextGradeEditorResult = true;

            await vm.EditAssessmentGradeCommand.ExecuteAsync(assessment);

            Assert.That(vm.SubjectGroups[0].Assessments, Has.Count.EqualTo(2));
        }

        [Test]
        public async Task EditAssessmentGradeCommand_WhenCanceled_DoesNotReloadStudentData()
        {
            Assessment assessment = AddAssessmentToTestStudent("Test 1");
            StudentDetailViewModel vm = new(_testStudent.Id, _dummyParentVm, _classService, _assessmentService, _dialogServiceStub, _navigationServiceStub);
            await Task.Delay(50);
            AddAssessmentToTestStudent("Test 2");
            _dialogServiceStub.NextGradeEditorResult = false;

            await vm.EditAssessmentGradeCommand.ExecuteAsync(assessment);

            Assert.That(vm.SubjectGroups[0].Assessments, Has.Count.EqualTo(1));
        }

        private Assessment AddAssessmentToTestStudent(string title)
        {
            Assessment assessment = new(title, DateTime.Now, 2.0, _testStudent.Id, _testSubject.Id, 1);

            FieldInfo? field = typeof(Student).GetField("_assessments", BindingFlags.NonPublic | BindingFlags.Instance);
            List<Assessment> list = (List<Assessment>)field!.GetValue(_testStudent)!;
            list.Add(assessment);

            return assessment;
        }
    }
}
