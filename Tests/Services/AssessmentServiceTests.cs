using At.luki0606.ClassPulse.Data;
using At.luki0606.ClassPulse.Data.Entities;
using At.luki0606.ClassPulse.Services;
using At.luki0606.ClassPulse.Tests.Stubs;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace At.luki0606.ClassPulse.Tests.Services
{
    [TestFixture]
    public class AssessmentServiceTests
    {
        private TestDbContextFactory _factory;
        private AppDbContext _dbContext;
        private AssessmentService _assessmentService;

        [SetUp]
        public void SetUp()
        {
            _factory = TestDbContextFactory.ForInMemoryDatabase();
            _dbContext = _factory.CreateDbContext();
            _assessmentService = new AssessmentService(_factory);
        }

        [TearDown]
        public void TearDown()
        {
            _dbContext.Database.EnsureDeleted();
            _dbContext.Dispose();
        }

        [Test]
        public async Task AddSubjectNoteAsync_AddsNoteToDatabaseAndReturnsIt()
        {
            SchoolClass schoolClass = new("4AHIF", "2025/2026");
            Student student = new("Max", "Mustermann", schoolClass.Id);
            Subject subject = new("Mathematik", "M");

            _dbContext.SchoolClasses.Add(schoolClass);
            _dbContext.Students.Add(student);
            _dbContext.Subjects.Add(subject);
            await _dbContext.SaveChangesAsync();

            string text = " Needs more focus.  ";

            SubjectNote result = await _assessmentService.AddSubjectNoteAsync(student.Id, subject.Id, text);

            Assert.That(result, Is.Not.Null);
            Assert.That(result.Id, Is.Not.EqualTo(Guid.Empty));
            Assert.That(result.Text, Is.EqualTo("Needs more focus."));
            Assert.That(result.StudentId, Is.EqualTo(student.Id));
            Assert.That(result.SubjectId, Is.EqualTo(subject.Id));

            SubjectNote? dbNote = await _dbContext.SubjectNotes.FindAsync(result.Id);
            Assert.That(dbNote, Is.Not.Null);
        }

        [Test]
        public async Task AddSubjectNoteAsync_UsesInjectedTimeProviderForCreatedAt()
        {
            DateTimeOffset fixedUtcNow = new(2026, 6, 15, 8, 30, 0, TimeSpan.Zero);
            FixedTimeProvider timeProvider = new(fixedUtcNow, TimeZoneInfo.Utc);
            AssessmentService service = new(_factory, timeProvider);

            SchoolClass schoolClass = new("4AHIF", "2025/2026");
            Student student = new("Max", "Mustermann", schoolClass.Id);
            Subject subject = new("Mathematik", "M");

            _dbContext.SchoolClasses.Add(schoolClass);
            _dbContext.Students.Add(student);
            _dbContext.Subjects.Add(subject);
            await _dbContext.SaveChangesAsync();

            SubjectNote result = await service.AddSubjectNoteAsync(student.Id, subject.Id, "Fixed timestamp note");

            Assert.That(result.CreatedAt, Is.EqualTo(new DateTime(2026, 6, 15, 8, 30, 0, DateTimeKind.Unspecified)));
        }

        private sealed class FixedTimeProvider(DateTimeOffset utcNow, TimeZoneInfo localTimeZone) : TimeProvider
        {
            public override DateTimeOffset GetUtcNow()
            {
                return utcNow;
            }

            public override TimeZoneInfo LocalTimeZone => localTimeZone;
        }

        [Test]
        public void CalculateSubjectAverage_WithEmptyList_ReturnsZero()
        {
            double result = _assessmentService.CalculateSubjectAverage([]);

            Assert.That(result, Is.Zero);
        }

        [Test]
        public void CalculateSubjectAverage_WithAssessments_CalculatesCorrectWeightedAverage()
        {
            Guid studentId = Guid.NewGuid();
            Guid subjectId = Guid.NewGuid();
            DateTime date = DateTime.Now;

            List<Assessment> assessments =
            [
                new("Test 1", date, 2.0, studentId, subjectId, weight: 1.0), // Grade 2, Weight 1 -> Sum = 2
                new("Test 2", date, 4.0, studentId, subjectId, weight: 2.0)  // Grade 4, Weight 2 -> Sum = 8
            ];
            // Total weighted = 10, Total weight = 3 -> 10 / 3 = 3.333... -> 3.33

            double result = _assessmentService.CalculateSubjectAverage(assessments);

            Assert.That(result, Is.EqualTo(3.33));
        }

        [Test]
        public void CalculateSubjectAverage_ExcludesUngradedAssessments()
        {
            Guid studentId = Guid.NewGuid();
            Guid subjectId = Guid.NewGuid();

            List<Assessment> assessments =
            [
                new("Test 1", DateTime.Now, 3.0, studentId, subjectId),
                Assessment.CreateUngraded("Test 2", DateTime.Now, studentId, subjectId)
            ];

            double result = _assessmentService.CalculateSubjectAverage(assessments);

            Assert.That(result, Is.EqualTo(3.0));
        }

        [Test]
        public void HasPerformanceDrop_ExcludesUngradedAssessments()
        {
            Guid studentId = Guid.NewGuid();
            Guid subjectId = Guid.NewGuid();

            List<Assessment> assessments =
            [
                new("T1", new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Local), 1.0, studentId, subjectId),
                new("T2", new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Local), 5.0, studentId, subjectId),
                Assessment.CreateUngraded("T3", new DateTime(2026, 3, 1, 0, 0, 0, DateTimeKind.Local), studentId, subjectId)
            ];

            bool result = _assessmentService.HasPerformanceDrop(assessments);

            Assert.That(result, Is.False);
        }

        [Test]
        public async Task CreateClassAssessmentAsync_DoesNotChangeStudentAverage_UntilGraded()
        {
            SchoolClass schoolClass = new("4AHIF", "2025/2026");
            Subject subject = new("Informatik", "INF");
            Student student = new("Max", "Mustermann", schoolClass.Id);
            Assessment existing = new("Test 1", DateTime.Now, 2.0, student.Id, subject.Id);
            _dbContext.SchoolClasses.Add(schoolClass);
            _dbContext.Subjects.Add(subject);
            _dbContext.Students.Add(student);
            _dbContext.Assessments.Add(existing);
            await _dbContext.SaveChangesAsync();

            List<Assessment> created = await _assessmentService.CreateClassAssessmentAsync(schoolClass.Id, subject.Id, "Test 2", DateTime.Now);

            Assert.That(_assessmentService.CalculateSubjectAverage(await LoadAssessmentsAsync(student.Id)), Is.EqualTo(2.0));

            await _assessmentService.UpdateAssessmentGradeAsync(created[0].Id, 4.0);

            Assert.That(_assessmentService.CalculateSubjectAverage(await LoadAssessmentsAsync(student.Id)), Is.EqualTo(3.0));
        }

        [Test]
        public async Task UpdateAssessmentFeedbackAsync_OnUngradedResult_SavesFeedbackAndKeepsItUngraded()
        {
            SchoolClass schoolClass = new("4AHIF", "2025/2026");
            Subject subject = new("Informatik", "INF");
            Student student = new("Max", "Mustermann", schoolClass.Id);
            Assessment assessment = Assessment.CreateUngraded("Test", DateTime.Now, student.Id, subject.Id);
            _dbContext.SchoolClasses.Add(schoolClass);
            _dbContext.Subjects.Add(subject);
            _dbContext.Students.Add(student);
            _dbContext.Assessments.Add(assessment);
            await _dbContext.SaveChangesAsync();

            await _assessmentService.UpdateAssessmentFeedbackAsync(assessment.Id, "  Gut  ", "Mehr üben");

            await using AppDbContext freshContext = _factory.CreateDbContext();
            Assessment? updated = await freshContext.Assessments.FindAsync(assessment.Id);
            Assert.That(updated, Is.Not.Null);
            Assert.That(updated!.PositiveFeedback, Is.EqualTo("Gut"));
            Assert.That(updated.ImprovementNotes, Is.EqualTo("Mehr üben"));
            Assert.That(updated.IsGraded, Is.False);
        }

        [Test]
        public void UpdateAssessmentFeedbackAsync_WithInvalidId_ThrowsInvalidOperationException()
        {
            Assert.That(async () => await _assessmentService.UpdateAssessmentFeedbackAsync(Guid.NewGuid(), null, null),
                Throws.InvalidOperationException);
        }

        [Test]
        public void CalculateSubjectAverage_ExcludesNonParticipatingAssessments()
        {
            Guid studentId = Guid.NewGuid();
            Guid subjectId = Guid.NewGuid();
            DateTime date = DateTime.Now;

            List<Assessment> assessments =
            [
                new("Test 1", date, 2.0, studentId, subjectId, weight: 1.0, hasParticipated: true),
                new("Test 2", date, 0.0, studentId, subjectId, weight: 1.0, hasParticipated: false) // Missed exam due to illness
            ];

            double result = _assessmentService.CalculateSubjectAverage(assessments);

            Assert.That(result, Is.EqualTo(2.0));
        }

        [Test]
        public void CalculateSubjectAverage_ExcludesZeroGradeAssessments()
        {
            Guid studentId = Guid.NewGuid();
            Guid subjectId = Guid.NewGuid();
            DateTime date = DateTime.Now;

            List<Assessment> assessments =
            [
                new("Test 1", date, 3.0, studentId, subjectId, weight: 1.0),
                new("Test 2", date, 0.0, studentId, subjectId, weight: 1.0) // 0 grade = did not attend
            ];

            double result = _assessmentService.CalculateSubjectAverage(assessments);

            Assert.That(result, Is.EqualTo(3.0));
        }

        [Test]
        public void CalculateSubjectAverage_WhenAllAssessmentsNonParticipating_ReturnsZero()
        {
            Guid studentId = Guid.NewGuid();
            Guid subjectId = Guid.NewGuid();
            DateTime date = DateTime.Now;

            List<Assessment> assessments =
            [
                new("Test 1", date, 0.0, studentId, subjectId, weight: 1.0),
                new("Test 2", date, 0.0, studentId, subjectId, weight: 1.0, hasParticipated: false)
            ];

            double result = _assessmentService.CalculateSubjectAverage(assessments);

            Assert.That(result, Is.Zero);
        }

        [Test]
        public async Task CreateClassAssessmentAsync_WithStudents_CreatesAssessmentsForAllStudents()
        {
            SchoolClass schoolClass = new("4AHIF", "2025/2026");
            Subject subject = new("Informatik", "INF");
            _dbContext.SchoolClasses.Add(schoolClass);
            _dbContext.Subjects.Add(subject);

            Student student1 = new("Max", "Mustermann", schoolClass.Id);
            Student student2 = new("Erika", "Musterfrau", schoolClass.Id);
            _dbContext.Students.AddRange(student1, student2);
            await _dbContext.SaveChangesAsync();

            DateTime date = new(2026, 6, 1, 0, 0, 0, DateTimeKind.Local);
            List<Assessment> result = await _assessmentService.CreateClassAssessmentAsync(schoolClass.Id, subject.Id, "Schularbeit", date, weight: 2.0);

            Assert.That(result, Is.Not.Null);
            Assert.That(result.Count, Is.EqualTo(2));
            Assert.That(await _dbContext.Assessments.CountAsync(), Is.EqualTo(2));

            foreach (Assessment assessment in result)
            {
                Assert.That(assessment.Title, Is.EqualTo("Schularbeit"));
                Assert.That(assessment.Grade, Is.EqualTo(0.0));
                Assert.That(assessment.IsGraded, Is.False);
                Assert.That(assessment.CountsInStatistics, Is.False);
                Assert.That(assessment.Weight, Is.EqualTo(2.0));
                Assert.That(assessment.SubjectId, Is.EqualTo(subject.Id));
                Assert.That(assessment.HasParticipated, Is.True);
            }
        }

        [Test]
        public async Task CreateClassAssessmentAsync_WithNoStudents_ThrowsInvalidOperationException()
        {
            SchoolClass schoolClass = new("4AHIF", "2025/2026");
            Subject subject = new("Informatik", "INF");
            _dbContext.SchoolClasses.Add(schoolClass);
            _dbContext.Subjects.Add(subject);
            await _dbContext.SaveChangesAsync();

            async Task action()
            {
                await _assessmentService.CreateClassAssessmentAsync(schoolClass.Id, subject.Id, "Test", DateTime.Now);
            }

            InvalidOperationException? ex = await Assert.ThrowsAsync<InvalidOperationException>(action);

            Assert.That(ex?.Message, Is.EqualTo("No students found in the specified class."));
        }

        [TestCase(2, false)] // less than 3 assessments, cannot evaluate
        [TestCase(3, false)] // not a significant increase in grade (2.0 -> 2.3)
        [TestCase(4, true)]  // strong performance drop (1.0 -> 4.5)
        public void HasPerformanceDrop_EvaluatesCorrectly(int scenario, bool expectedResult)
        {
            Guid studentId = Guid.NewGuid();
            Guid subjectId = Guid.NewGuid();
            List<Assessment> assessments = [];

            if (scenario == 2)
            {
                assessments.Add(new("T1", new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Local), 1.0, studentId, subjectId));
                assessments.Add(new("T2", new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Local), 1.0, studentId, subjectId));
            }
            else if (scenario == 3)
            {
                assessments.Add(new("T1", new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Local), 2.0, studentId, subjectId));
                assessments.Add(new("T2", new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Local), 2.0, studentId, subjectId));
                assessments.Add(new("T3", new DateTime(2026, 3, 1, 0, 0, 0, DateTimeKind.Local), 2.3, studentId, subjectId));
            }
            else if (scenario == 4)
            {
                // older assessments have good grades, recent assessments have poor grades
                assessments.Add(new("T1", new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Local), 1.0, studentId, subjectId));
                assessments.Add(new("T2", new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Local), 1.0, studentId, subjectId));
                assessments.Add(new("T3", new DateTime(2026, 3, 1, 0, 0, 0, DateTimeKind.Local), 4.5, studentId, subjectId));
                assessments.Add(new("T4", new DateTime(2026, 4, 1, 0, 0, 0, DateTimeKind.Local), 4.5, studentId, subjectId));
            }

            bool result = _assessmentService.HasPerformanceDrop(assessments);

            Assert.That(result, Is.EqualTo(expectedResult));
        }

        [Test]
        public void HasPerformanceDrop_ExcludesNonParticipatingAssessments()
        {
            Guid studentId = Guid.NewGuid();
            Guid subjectId = Guid.NewGuid();

            // Older assessments: 1.0, 1.0, 1.0
            // Recent assessment: 5.0 (hasParticipated: false - was ill)
            List<Assessment> assessments =
            [
                new("T1", new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Local), 1.0, studentId, subjectId),
                new("T2", new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Local), 1.0, studentId, subjectId),
                new("T3", new DateTime(2026, 3, 1, 0, 0, 0, DateTimeKind.Local), 1.0, studentId, subjectId),
                new("T4", new DateTime(2026, 4, 1, 0, 0, 0, DateTimeKind.Local), 0.0, studentId, subjectId, hasParticipated: false)
            ];

            bool result = _assessmentService.HasPerformanceDrop(assessments);

            Assert.That(result, Is.False);
        }

        [Test]
        public async Task UpdateAssessmentGradeAsync_WithValidId_UpdatesGradeAndFeedback()
        {
            SchoolClass schoolClass = new("4AHIF", "2025/2026");
            Student student = new("Max", "Mustermann", schoolClass.Id);
            Subject subject = new("Mathematik", "M");
            Assessment assessment = new("Test", DateTime.Now, 3.0, student.Id, subject.Id);

            _dbContext.SchoolClasses.Add(schoolClass);
            _dbContext.Students.Add(student);
            _dbContext.Subjects.Add(subject);
            _dbContext.Assessments.Add(assessment);
            await _dbContext.SaveChangesAsync();

            await _assessmentService.UpdateAssessmentGradeAsync(assessment.Id, 1.5, "  Super  ", "  Keine  ");

            await using AppDbContext freshContext = _factory.CreateDbContext();
            Assessment? updated = await freshContext.Assessments.FindAsync(assessment.Id);
            Assert.That(updated, Is.Not.Null);
            Assert.That(updated.Grade, Is.EqualTo(1.5));
            Assert.That(updated.PositiveFeedback, Is.EqualTo("Super"));
            Assert.That(updated.ImprovementNotes, Is.EqualTo("Keine"));
            Assert.That(updated.HasParticipated, Is.True);
        }

        [Test]
        public async Task UpdateAssessmentGradeAsync_WithParticipationFalse_UpdatesSuccessfully()
        {
            SchoolClass schoolClass = new("4AHIF", "2025/2026");
            Student student = new("Max", "Mustermann", schoolClass.Id);
            Subject subject = new("Mathematik", "M");
            Assessment assessment = new("Test", DateTime.Now, 3.0, student.Id, subject.Id);

            _dbContext.SchoolClasses.Add(schoolClass);
            _dbContext.Students.Add(student);
            _dbContext.Subjects.Add(subject);
            _dbContext.Assessments.Add(assessment);
            await _dbContext.SaveChangesAsync();

            await _assessmentService.UpdateAssessmentGradeAsync(assessment.Id, 0.0, hasParticipated: false);

            await using AppDbContext freshContext = _factory.CreateDbContext();
            Assessment? updated = await freshContext.Assessments.FindAsync(assessment.Id);
            Assert.That(updated, Is.Not.Null);
            Assert.That(updated.HasParticipated, Is.False);
            Assert.That(updated.Grade, Is.EqualTo(0.0));
        }

        [Test]
        public async Task UpdateAssessmentGradeAsync_WithInvalidId_ThrowsInvalidOperationException()
        {
            Subject subject = new("Mathematik", "M");
            _dbContext.Subjects.Add(subject);

            Student student = new("Max", "Mustermann", Guid.NewGuid());
            _dbContext.Students.Add(student);

            Assessment assessment = new("Test", DateTime.Now, 3.0, student.Id, subject.Id);
            _dbContext.Assessments.Add(assessment);

            await _dbContext.SaveChangesAsync();

            async Task action()
            {
                await _assessmentService.UpdateAssessmentGradeAsync(Guid.NewGuid(), 2.0);
            }

            InvalidOperationException? ex = await Assert.ThrowsAsync<InvalidOperationException>(action);

            Assert.That(ex?.Message, Is.EqualTo("Assessment not found."));
        }

        [Test]
        public async Task GetAssessmentsByTitleAndSubjectAsync_AfterEditingLegacyRowWithSurroundingSpaces_StillMatchesAllRows()
        {
            using SqliteConnection connection = new("Data Source=:memory:");
            await connection.OpenAsync();
            DbContextOptions<AppDbContext> options = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite(connection)
                .Options;
            TestDbContextFactory sqliteFactory = new(options);
            AssessmentService sqliteService = new(sqliteFactory);

            SchoolClass schoolClass = new("4AHIF", "2025/2026");
            Subject subject = new("Mathematik", "M");
            Student student1 = new("Anna", "Bauer", schoolClass.Id);
            Student student2 = new("Ben", "Huber", schoolClass.Id);
            Guid assessment1Id = Guid.NewGuid();
            Guid assessment2Id = Guid.NewGuid();

            await using (AppDbContext setupContext = sqliteFactory.CreateDbContext())
            {
                DatabaseSchemaUpdater.EnsureCreatedAndUpToDate(setupContext);
                setupContext.SchoolClasses.Add(schoolClass);
                setupContext.Subjects.Add(subject);
                setupContext.Students.AddRange(student1, student2);
                await setupContext.SaveChangesAsync();

                // Simulate legacy rows stored before titles were trimmed.
                await setupContext.Database.ExecuteSqlRawAsync(
                    "INSERT INTO Assessments (Id, Title, Date, Grade, Weight, HasParticipated, IsGraded, StudentId, SubjectId) " +
                    "VALUES ({0}, '  Legacy Test  ', '2026-06-01 08:00:00', 0.0, 1.0, 1, 0, {1}, {2})",
                    assessment1Id, student1.Id, subject.Id);
                await setupContext.Database.ExecuteSqlRawAsync(
                    "INSERT INTO Assessments (Id, Title, Date, Grade, Weight, HasParticipated, IsGraded, StudentId, SubjectId) " +
                    "VALUES ({0}, '  Legacy Test  ', '2026-06-01 08:00:00', 0.0, 1.0, 1, 0, {1}, {2})",
                    assessment2Id, student2.Id, subject.Id);
            }

            await sqliteService.UpdateAssessmentGradeAsync(assessment1Id, 2.0);

            List<Assessment> matchingByTrimmed = await sqliteService.GetAssessmentsByTitleAndSubjectAsync(schoolClass.Id, subject.Id, "Legacy Test");
            List<Assessment> matchingByLegacy = await sqliteService.GetAssessmentsByTitleAndSubjectAsync(schoolClass.Id, subject.Id, "  Legacy Test  ");

            Assert.Multiple(() =>
            {
                Assert.That(matchingByTrimmed, Has.Count.EqualTo(2));
                Assert.That(matchingByTrimmed[0].Title, Is.EqualTo("Legacy Test"));
                Assert.That(matchingByTrimmed[1].Title, Is.EqualTo("  Legacy Test  "));
                Assert.That(matchingByLegacy, Has.Count.EqualTo(2));
            });
        }

        private async Task<List<Assessment>> LoadAssessmentsAsync(Guid studentId)
        {
            await using AppDbContext freshContext = _factory.CreateDbContext();
            return await freshContext.Assessments.Where(a => a.StudentId == studentId).ToListAsync();
        }
    }
}
