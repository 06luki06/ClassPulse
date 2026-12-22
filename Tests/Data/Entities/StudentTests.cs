using At.luki0606.ClassPulse.Data.Entities;

namespace At.luki0606.ClassPulse.Tests.Data.Entities
{
    [TestFixture]
    public class StudentTests
    {
        private readonly Guid _validSchoolClassId = Guid.NewGuid();

        [Test]
        public void Constructor_WithValidArguments_SetsPropertiesCorrectlyAndTrimsStrings()
        {
            string firstName = "  Max  ";
            string lastName = "  Mustermann  ";
            string generalNotes = "  Sehr aufmerksam.  ";

            Student student = new(firstName, lastName, _validSchoolClassId, generalNotes);

            Assert.That(student.Id, Is.Not.EqualTo(Guid.Empty));
            Assert.That(student.FirstName, Is.EqualTo("Max"));
            Assert.That(student.LastName, Is.EqualTo("Mustermann"));
            Assert.That(student.FullName, Is.EqualTo("Max Mustermann"));
            Assert.That(student.SchoolClassId, Is.EqualTo(_validSchoolClassId));
            Assert.That(student.GeneralNotes, Is.EqualTo("Sehr aufmerksam."));
            Assert.That(student.SchoolClass, Is.Null);
            Assert.That(student.SubjectNotes, Is.Empty);
            Assert.That(student.Assessments, Is.Empty);
        }

        [Test]
        public void Constructor_WithDefaultOptionalArguments_SetsGeneralNotesToNull()
        {
            Student student = new("Max", "Mustermann", _validSchoolClassId);

            Assert.That(student.GeneralNotes, Is.Null);
        }

        [Test]
        public void Constructor_WithNullFirstName_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => _ = new Student(null!, "Mustermann", _validSchoolClassId));
        }

        [TestCase("")]
        [TestCase("   ")]
        public void Constructor_WithBlankFirstName_ThrowsArgumentException(string invalidFirstName)
        {
            Assert.Throws<ArgumentException>(() => _ = new Student(invalidFirstName, "Mustermann", _validSchoolClassId));
        }

        [Test]
        public void Constructor_WithNullLastName_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => _ = new Student("Max", null!, _validSchoolClassId));
        }

        [TestCase("")]
        [TestCase("   ")]
        public void Constructor_WithBlankLastName_ThrowsArgumentException(string invalidLastName)
        {
            Assert.Throws<ArgumentException>(() => _ = new Student("Max", invalidLastName, _validSchoolClassId));
        }

        [Test]
        public void Constructor_WithEmptySchoolClassId_ThrowsArgumentException()
        {
            Assert.Throws<ArgumentException>(() => _ = new Student("Max", "Mustermann", Guid.Empty));
        }

        [Test]
        public void UpdateDetails_WithValidArguments_UpdatesPropertiesAndTrimsStrings()
        {
            Student student = new("Max", "Mustermann", _validSchoolClassId, "Old notes");

            string newFirstName = "  Erika  ";
            string newLastName = "  Musterfrau  ";
            Guid newSchoolClassId = Guid.NewGuid();
            string newNotes = "  Neue Notiz.  ";

            student.UpdateDetails(newFirstName, newLastName, newSchoolClassId, newNotes);

            Assert.That(student.FirstName, Is.EqualTo("Erika"));
            Assert.That(student.LastName, Is.EqualTo("Musterfrau"));
            Assert.That(student.FullName, Is.EqualTo("Erika Musterfrau"));
            Assert.That(student.SchoolClassId, Is.EqualTo(newSchoolClassId));
            Assert.That(student.GeneralNotes, Is.EqualTo("Neue Notiz."));
        }

        [Test]
        public void UpdateDetails_WithNullFirstName_ThrowsArgumentNullException()
        {
            Student student = new("Max", "Mustermann", _validSchoolClassId);

            Assert.Throws<ArgumentNullException>(() => student.UpdateDetails(null!, "Mustermann", _validSchoolClassId));
        }

        [TestCase("")]
        [TestCase("   ")]
        public void UpdateDetails_WithBlankFirstName_ThrowsArgumentException(string invalidFirstName)
        {
            Student student = new("Max", "Mustermann", _validSchoolClassId);

            Assert.Throws<ArgumentException>(() => student.UpdateDetails(invalidFirstName, "Mustermann", _validSchoolClassId));
        }

        [Test]
        public void UpdateDetails_WithNullLastName_ThrowsArgumentNullException()
        {
            Student student = new("Max", "Mustermann", _validSchoolClassId);

            Assert.Throws<ArgumentNullException>(() => student.UpdateDetails("Max", null!, _validSchoolClassId));
        }

        [TestCase("")]
        [TestCase("   ")]
        public void UpdateDetails_WithBlankLastName_ThrowsArgumentException(string invalidLastName)
        {
            Student student = new("Max", "Mustermann", _validSchoolClassId);

            Assert.Throws<ArgumentException>(() => student.UpdateDetails("Max", invalidLastName, _validSchoolClassId));
        }

        [Test]
        public void UpdateDetails_WithEmptySchoolClassId_ThrowsArgumentException()
        {
            Student student = new("Max", "Mustermann", _validSchoolClassId);

            Assert.Throws<ArgumentException>(() => student.UpdateDetails("Max", "Mustermann", Guid.Empty));
        }

        [TestCase("  Updated notes.  ", "Updated notes.")]
        [TestCase(null, null)]
        [TestCase("   ", "")]
        public void UpdateGeneralNotes_WithVariousInputs_UpdatesAndTrimsCorrectly(string? input, string? expected)
        {
            Student student = new("Max", "Mustermann", _validSchoolClassId, "Initial");

            student.UpdateGeneralNotes(input);

            Assert.That(student.GeneralNotes, Is.EqualTo(expected));
        }

        [Test]
        public void Collections_AreReadOnly()
        {
            Student student = new("Max", "Mustermann", _validSchoolClassId);

            Assert.That(student.SubjectNotes, Is.InstanceOf<System.Collections.Generic.IReadOnlyCollection<SubjectNote>>());
            Assert.That(student.Assessments, Is.InstanceOf<System.Collections.Generic.IReadOnlyCollection<Assessment>>());
        }
    }
}
