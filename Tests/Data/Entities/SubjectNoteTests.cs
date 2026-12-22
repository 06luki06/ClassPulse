using At.luki0606.ClassPulse.Data.Entities;

namespace At.luki0606.ClassPulse.Tests.Data.Entities
{
    [TestFixture]
    public class SubjectNoteTests
    {
        private readonly Guid _validStudentId = Guid.NewGuid();
        private readonly Guid _validSubjectId = Guid.NewGuid();
        private readonly DateTime _fixedCreatedAt = new(2026, 6, 15, 10, 30, 0, DateTimeKind.Local);

        [Test]
        public void Constructor_WithValidArguments_SetsPropertiesCorrectlyAndTrimsText()
        {
            string text = "  Needs improvement in algebra.  ";

            SubjectNote note = new(text, _validStudentId, _validSubjectId, _fixedCreatedAt);

            Assert.That(note.Id, Is.Not.EqualTo(Guid.Empty));
            Assert.That(note.Text, Is.EqualTo("Needs improvement in algebra."));
            Assert.That(note.CreatedAt, Is.EqualTo(_fixedCreatedAt));
            Assert.That(note.StudentId, Is.EqualTo(_validStudentId));
            Assert.That(note.SubjectId, Is.EqualTo(_validSubjectId));
            Assert.That(note.Student, Is.Null);
            Assert.That(note.Subject, Is.Null);
        }

        [Test]
        public void Constructor_WithNullText_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => _ = new SubjectNote(null!, _validStudentId, _validSubjectId, _fixedCreatedAt));
        }

        [TestCase("")]
        [TestCase("   ")]
        public void Constructor_WithBlankText_ThrowsArgumentException(string invalidText)
        {
            Assert.Throws<ArgumentException>(() => _ = new SubjectNote(invalidText, _validStudentId, _validSubjectId, _fixedCreatedAt));
        }

        [Test]
        public void Constructor_WithEmptyStudentId_ThrowsArgumentException()
        {
            Assert.Throws<ArgumentException>(() => _ = new SubjectNote("Valid text", Guid.Empty, _validSubjectId, _fixedCreatedAt));
        }

        [Test]
        public void Constructor_WithEmptySubjectId_ThrowsArgumentException()
        {
            Assert.Throws<ArgumentException>(() => _ = new SubjectNote("Valid text", _validStudentId, Guid.Empty, _fixedCreatedAt));
        }

        [Test]
        public void UpdateText_WithValidText_UpdatesTextAndTrims()
        {
            SubjectNote note = new("Old text", _validStudentId, _validSubjectId, _fixedCreatedAt);
            string newText = "  Updated note text.  ";

            note.UpdateText(newText);

            Assert.That(note.Text, Is.EqualTo("Updated note text."));
        }

        [Test]
        public void UpdateText_WithNullText_ThrowsArgumentNullException()
        {
            SubjectNote note = new("Initial text", _validStudentId, _validSubjectId, _fixedCreatedAt);

            Assert.Throws<ArgumentNullException>(() => note.UpdateText(null!));
        }

        [TestCase("")]
        [TestCase("   ")]
        public void UpdateText_WithBlankText_ThrowsArgumentException(string invalidText)
        {
            SubjectNote note = new("Initial text", _validStudentId, _validSubjectId, _fixedCreatedAt);

            Assert.Throws<ArgumentException>(() => note.UpdateText(invalidText));
        }
    }
}
