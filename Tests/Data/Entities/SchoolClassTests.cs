using At.luki0606.ClassPulse.Data.Entities;

namespace At.luki0606.ClassPulse.Tests.Data.Entities
{
    [TestFixture]
    public class SchoolClassTests
    {
        [Test]
        public void Constructor_WithValidArguments_SetsPropertiesCorrectlyAndTrimsName()
        {
            string name = "  4AHIF  ";
            string schoolYear = "2025/2026";

            SchoolClass schoolClass = new(name, schoolYear);

            Assert.That(schoolClass.Id, Is.Not.EqualTo(Guid.Empty));
            Assert.That(schoolClass.Name, Is.EqualTo("4AHIF"));
            Assert.That(schoolClass.SchoolYear, Is.EqualTo(schoolYear));
            Assert.That(schoolClass.Students, Is.Not.Null);
            Assert.That(schoolClass.Students, Is.Empty);
        }

        [Test]
        public void Constructor_WithNullName_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => _ = new SchoolClass(null!, "2025/2026"));
        }

        [TestCase("")]
        [TestCase("   ")]
        public void Constructor_WithBlankName_ThrowsArgumentException(string invalidName)
        {
            Assert.Throws<ArgumentException>(() => _ = new SchoolClass(invalidName, "2025/2026"));
        }

        [TestCase("2025")]
        [TestCase("25/26")]
        [TestCase("2025-2026")]
        [TestCase("2025/26")]
        [TestCase("ABCD/EFGH")]
        [TestCase("2025/2026/2027")]
        [TestCase("")]
        [TestCase(null)]
        public void Constructor_WithInvalidSchoolYearFormat_ThrowsArgumentException(string? invalidSchoolYear)
        {
            Assert.Throws<ArgumentException>(() => _ = new SchoolClass("4AHIF", invalidSchoolYear!));
        }

        [Test]
        public void Update_WithValidArguments_UpdatesPropertiesAndTrimsName()
        {
            SchoolClass schoolClass = new("3AHIF", "2024/2025");
            string newName = "  4AHIF  ";
            string newSchoolYear = "2025/2026";

            schoolClass.Update(newName, newSchoolYear);

            Assert.That(schoolClass.Name, Is.EqualTo("4AHIF"));
            Assert.That(schoolClass.SchoolYear, Is.EqualTo(newSchoolYear));
        }

        [Test]
        public void Update_WithNullName_ThrowsArgumentNullException()
        {
            SchoolClass schoolClass = new("4AHIF", "2025/2026");

            Assert.Throws<ArgumentNullException>(() => schoolClass.Update(null!, "2025/2026"));
        }

        [TestCase("")]
        [TestCase("   ")]
        public void Update_WithBlankName_ThrowsArgumentException(string invalidName)
        {
            SchoolClass schoolClass = new("4AHIF", "2025/2026");

            Assert.Throws<ArgumentException>(() => schoolClass.Update(invalidName, "2025/2026"));
        }

        [TestCase("2026")]
        [TestCase("25-26")]
        [TestCase("2025/26")]
        public void Update_WithInvalidSchoolYearFormat_ThrowsArgumentException(string invalidSchoolYear)
        {
            SchoolClass schoolClass = new("4AHIF", "2025/2026");

            Assert.Throws<ArgumentException>(() => schoolClass.Update("4AHIF", invalidSchoolYear));
        }

        [Test]
        public void Students_Collection_IsReadOnly()
        {
            SchoolClass schoolClass = new("4AHIF", "2025/2026");

            Assert.That(schoolClass.Students, Is.Not.Null);
            Assert.That(schoolClass.Students, Is.InstanceOf<IReadOnlyCollection<Student>>());
        }

        [TestCase("2025/2026", true)]
        [TestCase("2025", false)]
        [TestCase("25/26", false)]
        [TestCase("2025-2026", false)]
        [TestCase("2025/26", false)]
        [TestCase("2025/2026\n", false)]
        [TestCase("٢٠٢٥/٢٠٢٦", false)]
        [TestCase("", false)]
        [TestCase(null, false)]
        public void IsValidSchoolYear_ReturnsExpectedResult(string? schoolYear, bool expected)
        {
            Assert.That(SchoolClass.IsValidSchoolYear(schoolYear), Is.EqualTo(expected));
        }
    }
}
