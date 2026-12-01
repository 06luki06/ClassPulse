using At.luki0606.ClassPulse.Data;
using At.luki0606.ClassPulse.Data.Entities;
using At.luki0606.ClassPulse.Services;
using At.luki0606.ClassPulse.Tests.Stubs;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace At.luki0606.ClassPulse.Tests.Services
{
    /// <summary>
    /// Checks on SQLite that each service operation uses its own short-lived <see cref="AppDbContext"/> (TD-01).
    /// </summary>
    [TestFixture]
    internal sealed class ServiceContextLifetimeTests
    {
        private string _directory = null!;
        private TestDbContextFactory _factory = null!;
        private ClassService _classService = null!;
        private AssessmentService _assessmentService = null!;
        private SchoolClass _schoolClass = null!;
        private Student _student = null!;
        private Subject _subject = null!;

        [SetUp]
        public async Task SetUp()
        {
            _directory = Directory.CreateTempSubdirectory("ClassPulseTests").FullName;

            // Pooling is off so that no connection keeps the file locked when TearDown deletes it.
            string connectionString = new SqliteConnectionStringBuilder { DataSource = Path.Combine(_directory, "test.db"), Pooling = false }.ToString();
            _factory = new TestDbContextFactory(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connectionString).Options);

            await using (AppDbContext context = _factory.CreateDbContext())
            {
                DatabaseSchemaUpdater.EnsureCreatedAndUpToDate(context);
            }

            _classService = new ClassService(_factory);
            _assessmentService = new AssessmentService(_factory);

            _schoolClass = await _classService.CreateClassAsync("1A", "2025/2026");
            _student = await _classService.AddStudentToSchoolClassAsync(_schoolClass.Id, "Max", "Mustermann", "Alte Notiz");
            _subject = await _classService.CreateSubjectAsync("Physik", "PH");
        }

        [TearDown]
        public void TearDown()
        {
            Directory.Delete(_directory, recursive: true);
        }

        [Test]
        public void OverlappingServiceCalls_DoNotThrow()
        {
            List<Task> calls = [];
            for (int i = 0; i < 20; i++)
            {
                calls.Add(Task.Run(() => _classService.GetAllClassesAsync()));
                calls.Add(Task.Run(() => _classService.GetStudentsByClassIdAsync(_schoolClass.Id)));
                calls.Add(Task.Run(() => _classService.GetStudentDetailsAsync(_student.Id)));
                calls.Add(Task.Run(() => _classService.GetAllSubjectsAsync()));
            }

            Assert.That(async () => await Task.WhenAll(calls), Throws.Nothing);
        }

        [Test]
        public async Task GetStudentDetailsAsync_AfterChangeByAnotherOperation_ReturnsChangedData()
        {
            Student? before = await _classService.GetStudentDetailsAsync(_student.Id);
            Assert.That(before?.GeneralNotes, Is.EqualTo("Alte Notiz"));

            await using (AppDbContext otherContext = _factory.CreateDbContext())
            {
                await otherContext.Database.ExecuteSqlRawAsync(
                    "UPDATE Students SET GeneralNotes = 'Neue Notiz' WHERE Id = {0}", _student.Id);
            }

            Student? after = await _classService.GetStudentDetailsAsync(_student.Id);

            Assert.That(after?.GeneralNotes, Is.EqualTo("Neue Notiz"));
        }

        [Test]
        public async Task GetStudentDetailsAsync_AfterContextIsDisposed_HasAutomaticallyIncludedNavigations()
        {
            await _assessmentService.CreateClassAssessmentAsync(_schoolClass.Id, _subject.Id, "Test 1", DateTime.Now);

            Student? student = await _classService.GetStudentDetailsAsync(_student.Id);

            Assert.That(student, Is.Not.Null);
            Assert.That(student!.SchoolClass?.Id, Is.EqualTo(_schoolClass.Id));
            Assessment assessment = student.Assessments.Single();
            Assert.That(assessment.Subject?.Code, Is.EqualTo("PH"));
            Assert.That(assessment.Student, Is.SameAs(student));
        }

        [Test]
        public async Task DeleteClassAsync_DeletesStudentsWithTheirAssessmentsAndNotes()
        {
            await _assessmentService.CreateClassAssessmentAsync(_schoolClass.Id, _subject.Id, "Test 1", DateTime.Now);
            await _assessmentService.AddSubjectNoteAsync(_student.Id, _subject.Id, "Notiz");

            await _classService.DeleteClassAsync(_schoolClass.Id);

            await using AppDbContext context = _factory.CreateDbContext();
            Assert.That(await context.SchoolClasses.CountAsync(), Is.Zero);
            Assert.That(await context.Students.CountAsync(), Is.Zero);
            Assert.That(await context.Assessments.CountAsync(), Is.Zero);
            Assert.That(await context.SubjectNotes.CountAsync(), Is.Zero);
        }

        [Test]
        public async Task UpdateAssessmentGradeAsync_WithEntityFromEarlierRead_SavesChange()
        {
            await _assessmentService.CreateClassAssessmentAsync(_schoolClass.Id, _subject.Id, "Test 1", DateTime.Now);
            Student? student = await _classService.GetStudentDetailsAsync(_student.Id);
            Guid assessmentId = student!.Assessments.Single().Id;

            await _assessmentService.UpdateAssessmentGradeAsync(assessmentId, 2.5);

            Student? reloaded = await _classService.GetStudentDetailsAsync(_student.Id);
            Assert.That(reloaded!.Assessments.Single().Grade, Is.EqualTo(2.5));
        }
    }
}
