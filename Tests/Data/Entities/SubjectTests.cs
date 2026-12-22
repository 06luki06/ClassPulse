using At.luki0606.ClassPulse.Data.Entities;

namespace At.luki0606.ClassPulse.Tests.Data.Entities
{
    [TestFixture]
    public class SubjectTests
    {
        [Test]
        public void Constructor_WithValidArguments_SetsPropertiesCorrectlyTrimsAndUppersCode()
        {
            string name = "  Mathematik  ";
            string code = "  m  ";

            Subject subject = new(name, code);

            Assert.That(subject.Id, Is.Not.EqualTo(Guid.Empty));
            Assert.That(subject.Name, Is.EqualTo("Mathematik"));
            Assert.That(subject.Code, Is.EqualTo("M"));
            Assert.That(subject.Assessments, Is.Empty);
            Assert.That(subject.SubjectNotes, Is.Empty);
        }

        [Test]
        public void Constructor_WithNullName_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => _ = new Subject(null!, "M"));
        }

        [TestCase("")]
        [TestCase("   ")]
        public void Constructor_WithBlankName_ThrowsArgumentException(string invalidName)
        {
            Assert.Throws<ArgumentException>(() => _ = new Subject(invalidName, "M"));
        }

        [Test]
        public void Constructor_WithNullCode_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => _ = new Subject("Mathematik", null!));
        }

        [TestCase("")]
        [TestCase("   ")]
        public void Constructor_WithBlankCode_ThrowsArgumentException(string invalidCode)
        {
            Assert.Throws<ArgumentException>(() => _ = new Subject("Mathematik", invalidCode));
        }

        [Test]
        public void Update_WithValidArguments_UpdatesPropertiesTrimsAndUppersCode()
        {
            Subject subject = new("Mathematik", "M");

            string newName = "  Informatik  ";
            string newCode = "  inf  ";

            subject.Update(newName, newCode);

            Assert.That(subject.Name, Is.EqualTo("Informatik"));
            Assert.That(subject.Code, Is.EqualTo("INF"));
        }

        [Test]
        public void Update_WithNullName_ThrowsArgumentNullException()
        {
            Subject subject = new("Mathematik", "M");

            Assert.Throws<ArgumentNullException>(() => subject.Update(null!, "INF"));
        }

        [TestCase("")]
        [TestCase("   ")]
        public void Update_WithBlankName_ThrowsArgumentException(string invalidName)
        {
            Subject subject = new("Mathematik", "M");

            Assert.Throws<ArgumentException>(() => subject.Update(invalidName, "INF"));
        }

        [Test]
        public void Update_WithNullCode_ThrowsArgumentNullException()
        {
            Subject subject = new("Mathematik", "M");

            Assert.Throws<ArgumentNullException>(() => subject.Update("Informatik", null!));
        }

        [TestCase("")]
        [TestCase("   ")]
        public void Update_WithBlankCode_ThrowsArgumentException(string invalidCode)
        {
            Subject subject = new("Mathematik", "M");

            Assert.Throws<ArgumentException>(() => subject.Update("Informatik", invalidCode));
        }

        [Test]
        public void Collections_AreReadOnly()
        {
            Subject subject = new("Mathematik", "M");

            Assert.That(subject.Assessments, Is.InstanceOf<System.Collections.Generic.IReadOnlyCollection<Assessment>>());
            Assert.That(subject.SubjectNotes, Is.InstanceOf<System.Collections.Generic.IReadOnlyCollection<SubjectNote>>());
        }
    }
}
