using At.luki0606.ClassPulse.Data;
using At.luki0606.ClassPulse.Data.Entities;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using System.Data.Common;
using System.Globalization;

namespace At.luki0606.ClassPulse.Tests.Data
{
    [TestFixture]
    public class DatabaseSchemaUpdaterTests
    {
        private SqliteConnection _connection = null!;
        private AppDbContext _context = null!;

        [SetUp]
        public void SetUp()
        {
            _connection = new SqliteConnection("Data Source=:memory:");
            _connection.Open();
            DbContextOptions<AppDbContext> options = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite(_connection)
                .Options;
            _context = new AppDbContext(options);
            DatabaseSchemaUpdater.EnsureCreatedAndUpToDate(_context, new CultureInfo("de"));
        }

        [TearDown]
        public void TearDown()
        {
            _context.Dispose();
            _connection.Dispose();
        }

        [Test]
        public void AddMissingColumns_ReAddsDroppedColumn_WithDefaultTrueForExistingRows()
        {
            Guid studentId = InsertStudent();
            _context.Database.ExecuteSqlRaw(
                "INSERT INTO Assessments (Id, Title, Date, Grade, Weight, HasParticipated, StudentId, SubjectId) " +
                "VALUES ({0}, 'Old', '2026-01-01', 2.0, 1.0, 1, {1}, {2})",
                Guid.NewGuid(), studentId, Guid.Parse("00000000-0000-0000-0000-000000000001"));
            _context.Database.ExecuteSqlRaw("ALTER TABLE Assessments DROP COLUMN HasParticipated;");
            Assert.That(GetColumns("Assessments"), Does.Not.Contain("HasParticipated"));

            DatabaseSchemaUpdater.AddMissingColumns(_context);

            Assert.That(GetColumns("Assessments"), Does.Contain("HasParticipated"));
            _context.ChangeTracker.Clear();
            Assessment loaded = _context.Assessments.Single();
            Assert.That(loaded.HasParticipated, Is.True);
        }

        [Test]
        public void AddMissingColumns_OnUpToDateSchema_DoesNothing()
        {
            List<string> before = GetColumns("Assessments");

            Assert.DoesNotThrow(() => DatabaseSchemaUpdater.AddMissingColumns(_context));

            Assert.That(GetColumns("Assessments"), Is.EquivalentTo(before));
        }

        [Test]
        public void HasParticipatedFalse_IsPersisted_DespiteDbDefaultTrue()
        {
            Guid studentId = InsertStudent();
            Assessment assessment = new("Missed", DateTime.Today, 0.0, studentId,
                Guid.Parse("00000000-0000-0000-0000-000000000001"));
            _context.Assessments.Add(assessment);
            _context.SaveChanges();
            _context.ChangeTracker.Clear();

            Assert.That(_context.Assessments.Single().HasParticipated, Is.False);
        }

        [Test]
        public void AddMissingColumns_ReAddsDroppedIsGradedColumn_WithDefaultTrueForExistingRows()
        {
            Guid studentId = InsertStudent();
            _context.Database.ExecuteSqlRaw(
                "INSERT INTO Assessments (Id, Title, Date, Grade, Weight, HasParticipated, IsGraded, StudentId, SubjectId) " +
                "VALUES ({0}, 'Old', '2026-01-01', 1.0, 1.0, 1, 1, {1}, {2})",
                Guid.NewGuid(), studentId, Guid.Parse("00000000-0000-0000-0000-000000000001"));
            _context.Database.ExecuteSqlRaw("ALTER TABLE Assessments DROP COLUMN IsGraded;");
            Assert.That(GetColumns("Assessments"), Does.Not.Contain("IsGraded"));

            DatabaseSchemaUpdater.AddMissingColumns(_context);

            Assert.That(GetColumns("Assessments"), Does.Contain("IsGraded"));
            _context.ChangeTracker.Clear();
            Assert.That(_context.Assessments.Single().IsGraded, Is.True);
        }

        [Test]
        public void IsGradedFalse_IsPersisted_DespiteDbDefaultTrue()
        {
            Guid studentId = InsertStudent();
            Assessment assessment = Assessment.CreateUngraded("New", DateTime.Today, studentId,
                Guid.Parse("00000000-0000-0000-0000-000000000001"));
            _context.Assessments.Add(assessment);
            _context.SaveChanges();
            _context.ChangeTracker.Clear();

            Assessment loaded = _context.Assessments.Single();
            Assert.That(loaded.IsGraded, Is.False);
            Assert.That(loaded.Grade, Is.EqualTo(0.0));
            Assert.That(loaded.HasParticipated, Is.True);
        }

        [TestCase("de", "Mathematik", "M", "Deutsch", "D", "Sachunterricht", "SU")]
        [TestCase("en", "Mathematics", "M", "German", "G", "General Studies", "GS")]
        public void EnsureCreatedAndUpToDate_OnNewDatabase_SeedsSubjectsInGivenLanguage(
            string cultureName,
            string expectedMathName,
            string expectedMathCode,
            string expectedGermanName,
            string expectedGermanCode,
            string expectedGeneralStudiesName,
            string expectedGeneralStudiesCode)
        {
            using SqliteConnection connection = new("Data Source=:memory:");
            connection.Open();
            DbContextOptions<AppDbContext> options = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite(connection)
                .Options;

            using (AppDbContext setupContext = new(options))
            {
                DatabaseSchemaUpdater.EnsureCreatedAndUpToDate(setupContext, new CultureInfo(cultureName));
            }

            using AppDbContext verifyContext = new(options);
            Dictionary<Guid, Subject> subjects = verifyContext.Subjects.ToDictionary(s => s.Id);

            Assert.Multiple(() =>
            {
                Assert.That(subjects, Has.Count.EqualTo(3));
                Assert.That(subjects[Guid.Parse("00000000-0000-0000-0000-000000000001")].Name, Is.EqualTo(expectedMathName));
                Assert.That(subjects[Guid.Parse("00000000-0000-0000-0000-000000000001")].Code, Is.EqualTo(expectedMathCode));
                Assert.That(subjects[Guid.Parse("00000000-0000-0000-0000-000000000002")].Name, Is.EqualTo(expectedGermanName));
                Assert.That(subjects[Guid.Parse("00000000-0000-0000-0000-000000000002")].Code, Is.EqualTo(expectedGermanCode));
                Assert.That(subjects[Guid.Parse("00000000-0000-0000-0000-000000000003")].Name, Is.EqualTo(expectedGeneralStudiesName));
                Assert.That(subjects[Guid.Parse("00000000-0000-0000-0000-000000000003")].Code, Is.EqualTo(expectedGeneralStudiesCode));
            });
        }

        [Test]
        public void EnsureCreatedAndUpToDate_WhenCalledAgainWithDifferentLanguage_KeepsExistingSubjects()
        {
            using SqliteConnection connection = new("Data Source=:memory:");
            connection.Open();
            DbContextOptions<AppDbContext> options = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite(connection)
                .Options;

            using (AppDbContext firstContext = new(options))
            {
                DatabaseSchemaUpdater.EnsureCreatedAndUpToDate(firstContext, new CultureInfo("de"));
            }

            using (AppDbContext secondContext = new(options))
            {
                DatabaseSchemaUpdater.EnsureCreatedAndUpToDate(secondContext, new CultureInfo("en"));
            }

            using AppDbContext verifyContext = new(options);
            List<Subject> subjects = [.. verifyContext.Subjects];

            Assert.Multiple(() =>
            {
                Assert.That(subjects, Has.Count.EqualTo(3));
                Assert.That(subjects.Select(s => s.Name), Is.EquivalentTo(["Mathematik", "Deutsch", "Sachunterricht"]));
            });
        }

        [Test]
        public void EntityNavigationProperties_WithoutPrivateSetters_ArePopulatedByEfCore()
        {
            SchoolClass schoolClass = new("1A", "2025/2026");
            Student student = new("Max", "Mustermann", schoolClass.Id);
            Guid subjectId = Guid.Parse("00000000-0000-0000-0000-000000000001");
            Assessment assessment = new("Test", new DateTime(2026, 6, 15, 0, 0, 0, DateTimeKind.Unspecified), 2.0, student.Id, subjectId);
            SubjectNote note = new("Good progress", student.Id, subjectId, new DateTime(2026, 6, 15, 8, 30, 0, DateTimeKind.Unspecified));

            _context.SchoolClasses.Add(schoolClass);
            _context.Students.Add(student);
            _context.Assessments.Add(assessment);
            _context.SubjectNotes.Add(note);
            _context.SaveChanges();
            _context.ChangeTracker.Clear();

            Student loadedStudent = _context.Students.Include(s => s.SchoolClass).Single();
            Assessment loadedAssessment = _context.Assessments.Include(a => a.Student).Include(a => a.Subject).Single();
            SubjectNote loadedNote = _context.SubjectNotes.Include(n => n.Student).Include(n => n.Subject).Single();

            Assert.Multiple(() =>
            {
                Assert.That(loadedStudent.SchoolClass, Is.Not.Null);
                Assert.That(loadedStudent.SchoolClass!.Id, Is.EqualTo(schoolClass.Id));
                Assert.That(loadedAssessment.Student, Is.Not.Null);
                Assert.That(loadedAssessment.Student!.Id, Is.EqualTo(student.Id));
                Assert.That(loadedAssessment.Subject, Is.Not.Null);
                Assert.That(loadedAssessment.Subject!.Id, Is.EqualTo(subjectId));
                Assert.That(loadedNote.Student, Is.Not.Null);
                Assert.That(loadedNote.Student!.Id, Is.EqualTo(student.Id));
                Assert.That(loadedNote.Subject, Is.Not.Null);
                Assert.That(loadedNote.Subject!.Id, Is.EqualTo(subjectId));
            });
        }

        private Guid InsertStudent()
        {
            Guid classId = Guid.NewGuid();
            Guid studentId = Guid.NewGuid();
            _context.Database.ExecuteSqlRaw("INSERT INTO SchoolClasses (Id, Name, SchoolYear) VALUES ({0}, '1A', '2026')", classId);
            _context.Database.ExecuteSqlRaw(
                "INSERT INTO Students (Id, FirstName, LastName, SchoolClassId) VALUES ({0}, 'A', 'B', {1})",
                studentId, classId);
            return studentId;
        }

        private List<string> GetColumns(string table)
        {
            List<string> columns = [];
            using DbCommand command = _connection.CreateCommand();
            command.CommandText = $"PRAGMA table_info(\"{table}\");";
            using DbDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                columns.Add(reader.GetString(reader.GetOrdinal("name")));
            }
            return columns;
        }
    }
}
