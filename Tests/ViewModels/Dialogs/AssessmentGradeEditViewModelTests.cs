using At.luki0606.ClassPulse.Data.Entities;
using At.luki0606.ClassPulse.Tests.Stubs;
using At.luki0606.ClassPulse.ViewModels.Dialogs;

namespace At.luki0606.ClassPulse.Tests.ViewModels.Dialogs
{
    [TestFixture]
    internal sealed class AssessmentGradeEditViewModelTests
    {
        private AssessmentServiceStub _assessmentService;
        private Guid _studentId;
        private Guid _subjectId;
        private Assessment _testAssessment;

        [SetUp]
        public void Setup()
        {
            _assessmentService = new AssessmentServiceStub();
            _studentId = Guid.NewGuid();
            _subjectId = Guid.NewGuid();

            _testAssessment = new Assessment("Math Test", DateTime.Now, 1.0, _studentId, _subjectId, 1);
        }

        [Test]
        public void Constructor_ShouldPopulateGradeEntries()
        {
            List<Assessment> assessments = [_testAssessment];

            AssessmentGradeEditViewModel vm = new("Math Test", assessments, _assessmentService);

            Assert.That(vm.Title, Is.EqualTo("Math Test"));
            Assert.That(vm.GradeEntries, Has.Count.EqualTo(1));
            Assert.That(vm.GradeEntries[0].AssessmentId, Is.EqualTo(_testAssessment.Id));
            Assert.That(vm.GradeEntries[0].Grade, Is.EqualTo(1.0));
            Assert.That(vm.GradeEntries[0].HasParticipated, Is.True);
            Assert.That(vm.IsConfirmed, Is.False);
        }

        [Test]
        public async Task SaveAsync_ShouldUpdateAssessmentGradesAndConfirm()
        {
            Guid schoolClassId = Guid.NewGuid();

            _assessmentService.RegisterStudentToClass(_studentId, schoolClassId);
            await _assessmentService.CreateClassAssessmentAsync(schoolClassId, _subjectId, "Math Test", DateTime.Now);

            List<Assessment> assessments = await _assessmentService.GetAssessmentsByTitleAndSubjectAsync(schoolClassId, _subjectId, "Math Test");

            AssessmentGradeEditViewModel vm = new("Math Test", assessments, _assessmentService);

            bool closeRequested = false;
            vm.OnCloseRequested += () => closeRequested = true;

            vm.GradeEntries[0].Grade = 2.0;
            vm.GradeEntries[0].PositiveFeedback = "Good job";
            vm.GradeEntries[0].ImprovementNotes = "Work on speed";

            await vm.SaveCommand.ExecuteAsync(null);

            Assert.That(vm.IsConfirmed, Is.True);
            Assert.That(closeRequested, Is.True);

            List<Assessment> updatedAssessments = await _assessmentService.GetAssessmentsByTitleAndSubjectAsync(schoolClassId, _subjectId, "Math Test");
            Assert.That(updatedAssessments[0].Grade, Is.EqualTo(2.0));
            Assert.That(updatedAssessments[0].PositiveFeedback, Is.EqualTo("Good job"));
            Assert.That(updatedAssessments[0].ImprovementNotes, Is.EqualTo("Work on speed"));
            Assert.That(updatedAssessments[0].HasParticipated, Is.True);
        }

        [Test]
        public async Task SaveAsync_WhenParticipationIsFalse_ShouldSaveUnattendedStatus()
        {
            Guid schoolClassId = Guid.NewGuid();

            _assessmentService.RegisterStudentToClass(_studentId, schoolClassId);
            await _assessmentService.CreateClassAssessmentAsync(schoolClassId, _subjectId, "Math Test", DateTime.Now);

            List<Assessment> assessments = await _assessmentService.GetAssessmentsByTitleAndSubjectAsync(schoolClassId, _subjectId, "Math Test");

            AssessmentGradeEditViewModel vm = new("Math Test", assessments, _assessmentService);

            vm.GradeEntries[0].HasParticipated = false;

            await vm.SaveCommand.ExecuteAsync(null);

            Assert.That(vm.IsConfirmed, Is.True);

            List<Assessment> updatedAssessments = await _assessmentService.GetAssessmentsByTitleAndSubjectAsync(schoolClassId, _subjectId, "Math Test");
            Assert.That(updatedAssessments[0].HasParticipated, Is.False);
            Assert.That(updatedAssessments[0].Grade, Is.EqualTo(0.0));
        }

        [Test]
        public void AssessmentGradeEntryDto_TogglingParticipation_UpdatesGrade()
        {
            AssessmentGradeEntryDto dto = new(Guid.NewGuid(), "Max", 2.0, null, null, hasParticipated: true);

            dto.HasParticipated = false;
            Assert.That(dto.Grade, Is.EqualTo(0.0));

            dto.HasParticipated = true;
            Assert.That(dto.Grade, Is.EqualTo(1.0));
        }

        [Test]
        public void AssessmentGradeEntryDto_SettingGradeToZero_UnchecksParticipation()
        {
            AssessmentGradeEntryDto dto = new(Guid.NewGuid(), "Max", 2.0, null, null, hasParticipated: true);

            dto.Grade = 0.0;
            Assert.That(dto.HasParticipated, Is.False);

            dto.Grade = 3.5;
            Assert.That(dto.HasParticipated, Is.True);
        }

        [TestCase(0.5)]
        [TestCase(0.3)]
        [TestCase(0.01)]
        [TestCase(0.99)]
        public void AssessmentGradeEntryDto_SettingGradeBetweenZeroAndOne_SnapsToOneAndKeepsParticipation(double grade)
        {
            AssessmentGradeEntryDto dto = new(Guid.NewGuid(), "Max", 1.0, null, null, hasParticipated: true);

            dto.Grade = grade;

            Assert.That(dto.Grade, Is.EqualTo(1.0));
            Assert.That(dto.HasParticipated, Is.True);
        }

        [TestCase(0.5)]
        [TestCase(0.3)]
        public void AssessmentGradeEntryDto_SettingGradeBetweenZeroAndOneWhileNotParticipating_SnapsToOneAndParticipates(double grade)
        {
            AssessmentGradeEntryDto dto = new(Guid.NewGuid(), "Max", 0.0, null, null, hasParticipated: false);

            dto.Grade = grade;

            Assert.That(dto.Grade, Is.EqualTo(1.0));
            Assert.That(dto.HasParticipated, Is.True);
        }

        [TestCase(0.5)]
        [TestCase(0.3)]
        public async Task SaveAsync_WithGradeBetweenZeroAndOne_SavesGradeOneWithoutException(double grade)
        {
            Guid schoolClassId = Guid.NewGuid();
            _assessmentService.RegisterStudentToClass(_studentId, schoolClassId);
            await _assessmentService.CreateClassAssessmentAsync(schoolClassId, _subjectId, "Math Test", DateTime.Now);
            List<Assessment> assessments = await _assessmentService.GetAssessmentsByTitleAndSubjectAsync(schoolClassId, _subjectId, "Math Test");
            AssessmentGradeEditViewModel vm = new("Math Test", assessments, _assessmentService);

            vm.GradeEntries[0].Grade = grade;

            await Assert.ThatAsync(async () => await vm.SaveCommand.ExecuteAsync(null), Throws.Nothing);
            Assert.That(vm.IsConfirmed, Is.True);
            List<Assessment> updatedAssessments = await _assessmentService.GetAssessmentsByTitleAndSubjectAsync(schoolClassId, _subjectId, "Math Test");
            Assert.That(updatedAssessments[0].Grade, Is.EqualTo(1.0));
            Assert.That(updatedAssessments[0].HasParticipated, Is.True);
        }

        [Test]
        public async Task SaveAsync_WithUntouchedUngradedEntry_KeepsItUngradedAndSavesFeedback()
        {
            Guid schoolClassId = Guid.NewGuid();
            _assessmentService.RegisterStudentToClass(_studentId, schoolClassId);
            await _assessmentService.CreateClassAssessmentAsync(schoolClassId, _subjectId, "Math Test", DateTime.Now);
            List<Assessment> assessments = await _assessmentService.GetAssessmentsByTitleAndSubjectAsync(schoolClassId, _subjectId, "Math Test");
            AssessmentGradeEditViewModel vm = new("Math Test", assessments, _assessmentService);
            Assert.That(vm.GradeEntries[0].IsGraded, Is.False);

            vm.GradeEntries[0].PositiveFeedback = "Gut gemacht";
            await vm.SaveCommand.ExecuteAsync(null);

            Assessment saved = (await _assessmentService.GetAssessmentsByTitleAndSubjectAsync(schoolClassId, _subjectId, "Math Test"))[0];
            Assert.That(saved.IsGraded, Is.False);
            Assert.That(saved.CountsInStatistics, Is.False);
            Assert.That(saved.PositiveFeedback, Is.EqualTo("Gut gemacht"));
        }

        [Test]
        public async Task SaveAsync_AfterGradingUngradedEntry_SavesGradedResult()
        {
            Guid schoolClassId = Guid.NewGuid();
            _assessmentService.RegisterStudentToClass(_studentId, schoolClassId);
            await _assessmentService.CreateClassAssessmentAsync(schoolClassId, _subjectId, "Math Test", DateTime.Now);
            List<Assessment> assessments = await _assessmentService.GetAssessmentsByTitleAndSubjectAsync(schoolClassId, _subjectId, "Math Test");
            AssessmentGradeEditViewModel vm = new("Math Test", assessments, _assessmentService);

            vm.GradeEntries[0].Grade = 3.0;
            await vm.SaveCommand.ExecuteAsync(null);

            Assessment saved = (await _assessmentService.GetAssessmentsByTitleAndSubjectAsync(schoolClassId, _subjectId, "Math Test"))[0];
            Assert.That(saved.IsGraded, Is.True);
            Assert.That(saved.Grade, Is.EqualTo(3.0));
            Assert.That(saved.CountsInStatistics, Is.True);
        }

        [Test]
        public void AssessmentGradeEntryDto_UncheckingParticipationOfUngradedEntry_MarksItGradedAsAbsent()
        {
            AssessmentGradeEntryDto dto = new(Guid.NewGuid(), "Max", 0.0, null, null, hasParticipated: true, isGraded: false);

            dto.HasParticipated = false;

            Assert.That(dto.IsGraded, Is.True);
            Assert.That(dto.Grade, Is.EqualTo(0.0));
        }

        [Test]
        public void AssessmentGradeEntryDto_ChangingOnlyFeedback_KeepsEntryUngraded()
        {
            AssessmentGradeEntryDto dto = new(Guid.NewGuid(), "Max", 0.0, null, null, hasParticipated: true, isGraded: false);

            dto.PositiveFeedback = "Gut";
            dto.ImprovementNotes = "Mehr üben";

            Assert.That(dto.IsGraded, Is.False);
        }

        [Test]
        public void Cancel_ShouldNotConfirmAndTriggerClose()
        {
            List<Assessment> assessments = [_testAssessment];
            AssessmentGradeEditViewModel vm = new("Math Test", assessments, _assessmentService);

            bool closeRequested = false;
            vm.OnCloseRequested += () => closeRequested = true;

            vm.CancelCommand.Execute(null);

            Assert.That(vm.IsConfirmed, Is.False);
            Assert.That(closeRequested, Is.True);
        }

        [Test]
        public async Task SaveAsync_WhenServiceThrowsAndDialogServiceProvided_ShowsErrorAndKeepsDialogOpen()
        {
            Assessment unknownAssessment = new("Unknown Test", DateTime.Now, 2.0, _studentId, _subjectId);
            DialogServiceStub dialogService = new();
            AssessmentGradeEditViewModel vm = new("Unknown Test", [unknownAssessment], _assessmentService, dialogService);

            bool closeRequested = false;
            vm.OnCloseRequested += () => closeRequested = true;

            await vm.SaveCommand.ExecuteAsync(null);

            Assert.That(vm.IsConfirmed, Is.False);
            Assert.That(closeRequested, Is.False);
            Assert.That(dialogService.ShownMessages, Has.Count.EqualTo(1));
        }
    }
}
