using At.luki0606.ClassPulse.Data;
using At.luki0606.ClassPulse.Data.Entities;
using At.luki0606.ClassPulse.Services;
using At.luki0606.ClassPulse.Tests.Stubs;

namespace At.luki0606.ClassPulse.Tests.Services
{
    [TestFixture]
    public class ClassServiceTests
    {
        private TestDbContextFactory _factory;
        private AppDbContext _dbContext;
        private ClassService _classService;

        [SetUp]
        public void SetUp()
        {
            _factory = TestDbContextFactory.ForInMemoryDatabase();
            _dbContext = _factory.CreateDbContext();
            _classService = new ClassService(_factory);
        }

        [TearDown]
        public void TearDown()
        {
            _dbContext.Database.EnsureDeleted();
            _dbContext.Dispose();
        }

        [Test]
        public async Task CreateClassAsync_AddsClassToDatabaseAndReturnsIt()
        {
            string name = "4AHIF";
            string schoolYear = "2025/2026";

            SchoolClass result = await _classService.CreateClassAsync(name, schoolYear);

            Assert.That(result, Is.Not.Null);
            Assert.That(result.Id, Is.Not.EqualTo(Guid.Empty));
            Assert.That(result.Name, Is.EqualTo(name));
            Assert.That(result.SchoolYear, Is.EqualTo(schoolYear));

            SchoolClass? dbClass = await _dbContext.SchoolClasses.FindAsync(result.Id);
            Assert.That(dbClass, Is.Not.Null);
        }

        [Test]
        public async Task AddStudentToSchoolClass_AddsStudentToDatabaseAndReturnsIt()
        {
            SchoolClass schoolClass = new("4AHIF", "2025/2026");
            _dbContext.SchoolClasses.Add(schoolClass);
            await _dbContext.SaveChangesAsync();

            string firstName = "Max";
            string lastName = "Mustermann";
            string notes = "Test note";

            Student result = await _classService.AddStudentToSchoolClassAsync(schoolClass.Id, firstName, lastName, notes);

            Assert.That(result, Is.Not.Null);
            Assert.That(result.Id, Is.Not.EqualTo(Guid.Empty));
            Assert.That(result.FirstName, Is.EqualTo(firstName));
            Assert.That(result.LastName, Is.EqualTo(lastName));
            Assert.That(result.SchoolClassId, Is.EqualTo(schoolClass.Id));
            Assert.That(result.GeneralNotes, Is.EqualTo(notes));

            Student? dbStudent = await _dbContext.Students.FindAsync(result.Id);
            Assert.That(dbStudent, Is.Not.Null);
        }

        [Test]
        public async Task GetAllClassesAsync_ReturnsOrderedClassesWithStudents()
        {
            SchoolClass classA = new("B Klasse", "2025/2026");
            SchoolClass classB = new("A Klasse", "2025/2026");
            _dbContext.SchoolClasses.AddRange(classA, classB);
            await _dbContext.SaveChangesAsync();

            List<SchoolClass> result = await _classService.GetAllClassesAsync();

            Assert.That(result, Is.Not.Null);
            Assert.That(result, Has.Count.EqualTo(2));
            Assert.That(result[0].Name, Is.EqualTo("A Klasse"));
            Assert.That(result[1].Name, Is.EqualTo("B Klasse"));
        }

        [Test]
        public async Task GetStudentDetailsAsync_WithValidId_ReturnsStudentWithIncludes()
        {
            SchoolClass schoolClass = new("4AHIF", "2025/2026");
            Student student = new("Max", "Mustermann", schoolClass.Id);
            _dbContext.SchoolClasses.Add(schoolClass);
            _dbContext.Students.Add(student);
            await _dbContext.SaveChangesAsync();

            Student? result = await _classService.GetStudentDetailsAsync(student.Id);

            Assert.That(result, Is.Not.Null);
            Assert.That(result.Id, Is.EqualTo(student.Id));
            Assert.That(result.SchoolClass, Is.Not.Null);
            Assert.That(result.SchoolClass.Id, Is.EqualTo(schoolClass.Id));
            Assert.That(result.Assessments, Is.Empty);
            Assert.That(result.SubjectNotes, Is.Empty);
        }

        [Test]
        public async Task GetStudentDetailsAsync_WithInvalidId_ReturnsNull()
        {
            Student? result = await _classService.GetStudentDetailsAsync(Guid.NewGuid());

            Assert.That(result, Is.Null);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        public async Task SearchStudentAsync_WithEmptySearchTerm_ReturnsEmptyList(string? invalidTerm)
        {
            List<Student> result = await _classService.SearchStudentAsync(invalidTerm!);

            Assert.That(result, Is.Not.Null);
            Assert.That(result, Is.Empty);
        }

        [Test]
        public async Task SearchStudentAsync_WithMatchingTerm_ReturnsFilteredAndOrderedStudents()
        {
            SchoolClass school = new("4AHIF", "2025/2026");
            _dbContext.SchoolClasses.Add(school);
            await _dbContext.SaveChangesAsync();

            // In-memory db is case sensitive
            Student student1 = new("max", "huber", school.Id);
            Student student2 = new("maximilian", "auer", school.Id);
            Student student3 = new("anna", "schmidt", school.Id);
            _dbContext.Students.AddRange(student1, student2, student3);
            await _dbContext.SaveChangesAsync();

            List<Student> result = await _classService.SearchStudentAsync("max");

            Assert.That(result, Is.Not.Null);
            Assert.That(result, Has.Count.EqualTo(2));
            Assert.That(result[0].LastName, Is.EqualTo("auer"));
            Assert.That(result[1].LastName, Is.EqualTo("huber"));
        }

        [TestCase("%")]
        [TestCase("_")]
        [TestCase("\\")]
        public async Task SearchStudentAsync_WithLikeWildcards_TreatsCharactersLiterally(string wildcardTerm)
        {
            SchoolClass school = new("4AHIF", "2025/2026");
            _dbContext.SchoolClasses.Add(school);
            await _dbContext.SaveChangesAsync();

            _dbContext.Students.Add(new Student("Max", "Huber", school.Id));
            await _dbContext.SaveChangesAsync();

            List<Student> result = await _classService.SearchStudentAsync(wildcardTerm);

            Assert.That(result, Is.Empty);
        }

        [Test]
        public async Task DeleteClassAsync_IdNotFound_ReturnsNull()
        {
            SchoolClass? school = await _classService.DeleteClassAsync(Guid.NewGuid());
            Assert.That(school, Is.Null);
        }

        [Test]
        public async Task DeleteClassAsync_ReturnsDeletedClass()
        {
            SchoolClass schoolClass = new("1a", "2026/2027");
            _dbContext.SchoolClasses.Add(schoolClass);
            await _dbContext.SaveChangesAsync();

            SchoolClass? deletedSchoolClass = await _classService.DeleteClassAsync(schoolClass.Id);
            Assert.That(deletedSchoolClass, Is.Not.Null);
            Assert.That(deletedSchoolClass.Id, Is.EqualTo(schoolClass.Id));
        }

        [Test]
        public async Task GetStudentsByClassIdAsync_ValiId_ReturnsStudents()
        {
            SchoolClass schoolClass = new("1a", "2026/2027");
            _dbContext.SchoolClasses.Add(schoolClass);
            await _dbContext.SaveChangesAsync();

            Student student1 = new("Max", "Mustermann", schoolClass.Id);
            Student student2 = new("Anna", "Musterfrau", Guid.NewGuid()); // is not in the class
            Student student3 = new("John", "Doe", schoolClass.Id);
            Student student4 = new("Alfred", "Mustermann", schoolClass.Id);
            _dbContext.Students.AddRange(student1, student2, student3, student4);
            await _dbContext.SaveChangesAsync();

            List<Student> studentsInClass = await _classService.GetStudentsByClassIdAsync(schoolClass.Id);
            Assert.That(studentsInClass, Is.Not.Null);
            Assert.That(studentsInClass, Has.Count.EqualTo(3));
            Assert.That(studentsInClass, Is.Ordered.By("LastName").Then.By("FirstName"));
            Assert.That(studentsInClass[0].LastName, Is.EqualTo("Doe"));
            Assert.That(studentsInClass[1].LastName, Is.EqualTo("Mustermann"));
            Assert.That(studentsInClass[1].FirstName, Is.EqualTo("Alfred"));
            Assert.That(studentsInClass[2].LastName, Is.EqualTo("Mustermann"));
            Assert.That(studentsInClass[2].FirstName, Is.EqualTo("Max"));
        }

        [Test]
        public async Task GetAllSubjectsAsync_ReturnsOrderedSubjects()
        {
            await _classService.CreateSubjectAsync("a_subject", "A001");
            await _classService.CreateSubjectAsync("c_subject", "C001");
            await _classService.CreateSubjectAsync("b_subject", "B001");
            await _dbContext.SaveChangesAsync();
            List<Subject> subjects = await _classService.GetAllSubjectsAsync();

            Assert.That(subjects, Is.Not.Null);
            Assert.That(subjects, Has.Count.GreaterThan(0));
            Assert.That(subjects, Is.Ordered.By("Name"));
            Assert.That(subjects[0].Name, Is.EqualTo("a_subject"));
            Assert.That(subjects[1].Name, Is.EqualTo("b_subject"));
            Assert.That(subjects[2].Name, Is.EqualTo("c_subject"));
        }

        [Test]
        public async Task RemoveStudentFromClassAsync_RemovesStuden()
        {
            SchoolClass schoolClass = await _classService.CreateClassAsync("TestClass", "2026/2027");
            Student newStudent = await _classService.AddStudentToSchoolClassAsync(schoolClass.Id, "Test", "User");

            List<Student> students = await _classService.GetStudentsByClassIdAsync(schoolClass.Id);
            Assert.That(students, Has.Count.EqualTo(1));

            Student? student = await _classService.RemoveStudentFromClassAsync(schoolClass.Id, newStudent.Id);
            Assert.That(student, Is.Not.Null);
            Assert.That(student.Id, Is.EqualTo(newStudent.Id));
            students = await _classService.GetStudentsByClassIdAsync(schoolClass.Id);
            Assert.That(students, Has.Count.EqualTo(0));
        }

        [Test]
        public async Task RemoveStudentFromClassAsync_StudentDoesNotExist()
        {
            SchoolClass schoolClass = await _classService.CreateClassAsync("TestClass", "2026/2027");

            Student? student = await _classService.RemoveStudentFromClassAsync(schoolClass.Id, Guid.NewGuid());
            Assert.That(student, Is.Null);
        }

        [Test]
        public async Task UpdateStudentGeneralNotesAsync_WithValidId_UpdatesNotesInDatabase()
        {
            SchoolClass schoolClass = new("4AHIF", "2025/2026");
            Student student = new("Max", "Mustermann", schoolClass.Id, "Alte Notiz");
            _dbContext.SchoolClasses.Add(schoolClass);
            _dbContext.Students.Add(student);
            await _dbContext.SaveChangesAsync();

            Student? updated = await _classService.UpdateStudentGeneralNotesAsync(student.Id, "  Neue Notiz  ");

            Assert.That(updated, Is.Not.Null);
            Assert.That(updated!.GeneralNotes, Is.EqualTo("Neue Notiz"));

            await using AppDbContext freshContext = _factory.CreateDbContext();
            Student? dbStudent = await freshContext.Students.FindAsync(student.Id);
            Assert.That(dbStudent, Is.Not.Null);
            Assert.That(dbStudent!.GeneralNotes, Is.EqualTo("Neue Notiz"));
        }

        [Test]
        public async Task UpdateStudentGeneralNotesAsync_WithInvalidId_ReturnsNull()
        {
            Student? result = await _classService.UpdateStudentGeneralNotesAsync(Guid.NewGuid(), "Notiz");

            Assert.That(result, Is.Null);
        }
    }
}
