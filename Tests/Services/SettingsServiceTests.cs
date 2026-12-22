using At.luki0606.ClassPulse.Data;
using At.luki0606.ClassPulse.Services;
using System.Globalization;

namespace At.luki0606.ClassPulse.Tests.Services
{
    [TestFixture]
    internal sealed class SettingsServiceTests
    {
        private string _tempFilePath;
        private SettingsService _service;

        [SetUp]
        public void Setup()
        {
            _tempFilePath = Path.Combine(Path.GetTempPath(), $"settings_test_{System.Guid.NewGuid()}.json");
            _service = new SettingsService(_tempFilePath);
        }

        [TearDown]
        public void TearDown()
        {
            if (File.Exists(_tempFilePath))
            {
                File.Delete(_tempFilePath);
            }

            string corruptBackupPath = $"{_tempFilePath}.corrupt";
            if (File.Exists(corruptBackupPath))
            {
                File.Delete(corruptBackupPath);
            }
        }

        [TestCase("de-DE", "de")]
        [TestCase("de-AT", "de")]
        [TestCase("en-US", "en")]
        [TestCase("fr-FR", "en")]
        public void LoadSettings_WhenFileDoesNotExist_ShouldReturnDefaultSettingsForSystemLanguage(string uiCultureName, string expectedLanguage)
        {
            CultureInfo originalUiCulture = Thread.CurrentThread.CurrentUICulture;
            Thread.CurrentThread.CurrentUICulture = new CultureInfo(uiCultureName);
            try
            {
                AppSettings settings = _service.LoadSettings();

                Assert.That(settings, Is.Not.Null);
                Assert.That(settings.Theme, Is.EqualTo("System"));
                Assert.That(settings.Language, Is.EqualTo(expectedLanguage));
                Assert.That(_service.LastLoadError, Is.Null);
            }
            finally
            {
                Thread.CurrentThread.CurrentUICulture = originalUiCulture;
            }
        }

        [Test]
        public void SaveSettings_ShouldCreateFileAndPersistValues()
        {
            AppSettings newSettings = new()
            {
                Theme = "Dark",
                Language = "en"
            };

            bool saved = _service.SaveSettings(newSettings, out string? errorMessage);

            Assert.That(saved, Is.True);
            Assert.That(errorMessage, Is.Null);
            Assert.That(File.Exists(_tempFilePath), Is.True);

            AppSettings loadedSettings = _service.LoadSettings();
            Assert.That(loadedSettings.Theme, Is.EqualTo("Dark"));
            Assert.That(loadedSettings.Language, Is.EqualTo("en"));
        }

        [Test]
        public void LoadSettings_WhenFileIsCorrupted_ShouldReportErrorBackUpFileAndReturnDefaults()
        {
            const string corruptJson = "{ invalid_json: ... }";
            File.WriteAllText(_tempFilePath, corruptJson);

            AppSettings settings = _service.LoadSettings();

            Assert.That(settings, Is.Not.Null);
            Assert.That(settings.Theme, Is.EqualTo("System"));
            Assert.That(_service.LastLoadError, Is.Not.Null.And.Not.Empty);
            Assert.That(File.Exists($"{_tempFilePath}.corrupt"), Is.True);
            Assert.That(File.ReadAllText($"{_tempFilePath}.corrupt"), Is.EqualTo(corruptJson));
            Assert.That(_service.ConsumeLoadError(), Is.Not.Null.And.Not.Empty);
            Assert.That(_service.ConsumeLoadError(), Is.Null);
        }

        [Test]
        public void LoadSettings_WhenFileCannotBeRead_ShouldReportErrorAndReturnDefaults()
        {
            File.WriteAllText(_tempFilePath, "{\"Theme\":\"Dark\"}");
            using FileStream lockStream = new(_tempFilePath, FileMode.Open, FileAccess.ReadWrite, FileShare.None);

            AppSettings settings = _service.LoadSettings();

            Assert.That(settings.Theme, Is.EqualTo("System"));
            Assert.That(_service.LastLoadError, Is.Not.Null.And.Not.Empty);
        }

        [Test]
        public void SaveSettings_WhenWriteFails_ShouldReturnFalseAndReportError()
        {
            string missingDirectoryPath = Path.Combine(Path.GetTempPath(), $"missing_{Guid.NewGuid()}", "settings.json");
            SettingsService service = new(missingDirectoryPath);

            bool saved = service.SaveSettings(new AppSettings(), out string? errorMessage);

            Assert.That(saved, Is.False);
            Assert.That(errorMessage, Is.Not.Null.And.Not.Empty);
        }

        [Test]
        public void SaveSettings_WithUnexpectedException_DoesNotSwallowIt()
        {
            SettingsService service = new(null!);

            Assert.Throws<ArgumentNullException>(() => service.SaveSettings(new AppSettings(), out _));
        }
    }
}
