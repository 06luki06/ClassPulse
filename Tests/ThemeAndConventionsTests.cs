using At.luki0606.ClassPulse.ViewModels;
using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace At.luki0606.ClassPulse.Tests
{
    [TestFixture]
    internal sealed class ThemeAndConventionsTests
    {
        private static readonly XNamespace _avaloniaNs = "https://github.com/avaloniaui";
        private static readonly XNamespace _xamlNs = "http://schemas.microsoft.com/winfx/2006/xaml";

        private static string ReadRepositoryFile(string relativePath)
        {
            DirectoryInfo? directory = new(TestContext.CurrentContext.TestDirectory);
            while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "ClassPulse.slnx")))
            {
                directory = directory.Parent;
            }

            Assert.That(directory, Is.Not.Null, "Repository root not found.");
            return File.ReadAllText(Path.Combine(directory!.FullName, relativePath));
        }

        [Test]
        public void AppTheme_LightAndDarkDictionaries_ContainTheSameKeys()
        {
            XDocument doc = XDocument.Parse(ReadRepositoryFile(@"ClassPulse\Styles\AppTheme.axaml"));
            Dictionary<string, XElement> light = GetThemeEntries(doc, "Light");
            Dictionary<string, XElement> dark = GetThemeEntries(doc, "Dark");

            Assert.That(dark.Keys, Is.EquivalentTo(light.Keys));
        }

        [TestCase("Light")]
        [TestCase("Dark")]
        public void AppTheme_InteractiveForegrounds_MeetWcagAaContrast(string themeKey)
        {
            XDocument doc = XDocument.Parse(ReadRepositoryFile(@"ClassPulse\Styles\AppTheme.axaml"));
            Dictionary<string, XElement> entries = GetThemeEntries(doc, themeKey);

            double primaryContrast = GetContrastRatio(entries, "PrimaryBrush", "PrimaryForegroundBrush");
            double accentContrast = GetContrastRatio(entries, "AccentButtonBrush", "AccentButtonForegroundBrush");
            double dangerContrast = GetContrastRatio(entries, "DangerBrush", "DangerForegroundBrush");

            Assert.Multiple(() =>
            {
                Assert.That(primaryContrast, Is.GreaterThanOrEqualTo(4.5), $"{themeKey} PrimaryBrush vs PrimaryForegroundBrush contrast was {primaryContrast:0.00}.");
                Assert.That(accentContrast, Is.GreaterThanOrEqualTo(4.5), $"{themeKey} AccentButtonBrush vs AccentButtonForegroundBrush contrast was {accentContrast:0.00}.");
                Assert.That(dangerContrast, Is.GreaterThanOrEqualTo(4.5), $"{themeKey} DangerBrush vs DangerForegroundBrush contrast was {dangerContrast:0.00}.");
            });
        }

        [TestCase(@"ClassPulse\Views\MainWindow.axaml")]
        [TestCase(@"ClassPulse\Views\HomeView.axaml")]
        [TestCase(@"ClassPulse\Views\ClassDetailView.axaml")]
        [TestCase(@"ClassPulse\Views\StudentDetailView.axaml")]
        [TestCase(@"ClassPulse\Views\SettingsView.axaml")]
        [TestCase(@"ClassPulse\Views\Dialogs\AssessmentGradeEditWindow.axaml")]
        [TestCase(@"ClassPulse\Views\Dialogs\InputDialogWindow.axaml")]
        public void Views_Always_UseThemeResourcesInsteadOfHardcodedColors(string relativePath)
        {
            string xaml = ReadRepositoryFile(relativePath);

            Assert.Multiple(() =>
            {
                Assert.That(xaml, Does.Not.Contain("Foreground=\"White\""), $"{relativePath} contains hardcoded Foreground=\"White\".");
                Assert.That(Regex.IsMatch(xaml, "\"#[0-9A-Fa-f]{6,8}\""), Is.False, $"{relativePath} contains a hardcoded hex color attribute.");
                Assert.That(Regex.IsMatch(xaml, @"BoxShadow=""[^""]*#[0-9A-Fa-f]{6,8}"""), Is.False, $"{relativePath} contains a hardcoded hex color in BoxShadow.");
            });
        }

        [Test]
        public void HomeView_SettingsTooltipAndPrimaryButton_UseLocalizedTextAndHighContrastForeground()
        {
            string xaml = ReadRepositoryFile(@"ClassPulse\Views\HomeView.axaml");

            Assert.Multiple(() =>
            {
                Assert.That(xaml, Does.Not.Contain("ToolTip.Tip=\"Einstellungen\""));
                Assert.That(xaml, Does.Contain("ToolTip.Tip=\"{x:Static res:Resources.Label_Settings}\""));
                Assert.That(xaml, Does.Not.Contain("Foreground=\"{DynamicResource PrimaryTextBrush}\""));
                Assert.That(xaml, Does.Contain("Foreground=\"{DynamicResource PrimaryForegroundBrush}\""));
            });
        }

        [Test]
        public void StudentDetailView_BackButton_UsesLocalizedResource()
        {
            string xaml = ReadRepositoryFile(@"ClassPulse\Views\StudentDetailView.axaml");

            Assert.Multiple(() =>
            {
                Assert.That(xaml, Does.Not.Contain("Text=\"Zurück\""));
                Assert.That(xaml, Does.Contain("Text=\"{x:Static res:Resources.Label_Back}\""));
            });
        }

        [TestCase(typeof(ClassDetailViewModel))]
        [TestCase(typeof(StudentDetailViewModel))]
        public void ViewModel_AsyncMethods_HaveAsyncSuffix(Type viewModelType)
        {
            List<string> offendingMethods =
            [
                .. viewModelType
                    .GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
                    .Where(m => !m.IsSpecialName
                        && m.GetCustomAttribute<CompilerGeneratedAttribute>() is null
                        && typeof(Task).IsAssignableFrom(m.ReturnType)
                        && !m.Name.EndsWith("Async", StringComparison.Ordinal))
                    .Select(m => m.Name)
            ];

            Assert.That(offendingMethods, Is.Empty, $"{viewModelType.Name} has Task-returning methods without Async suffix.");
        }

        private static Dictionary<string, XElement> GetThemeEntries(XDocument doc, string themeKey)
        {
            XElement? dictionary = doc
                .Descendants(_avaloniaNs + "ResourceDictionary")
                .FirstOrDefault(e => string.Equals((string?)e.Attribute(_xamlNs + "Key"), themeKey, StringComparison.Ordinal));

            Assert.That(dictionary, Is.Not.Null, $"Theme dictionary '{themeKey}' not found.");

            return dictionary!
                .Elements()
                .Where(e => e.Attribute(_xamlNs + "Key") is not null)
                .ToDictionary(e => (string)e.Attribute(_xamlNs + "Key")!, e => e, StringComparer.Ordinal);
        }

        private static double GetContrastRatio(Dictionary<string, XElement> entries, string backgroundKey, string foregroundKey)
        {
            (byte r1, byte g1, byte b1) = ResolveRgb(entries, backgroundKey);
            (byte r2, byte g2, byte b2) = ResolveRgb(entries, foregroundKey);

            double l1 = RelativeLuminance(r1, g1, b1);
            double l2 = RelativeLuminance(r2, g2, b2);

            double lighter = Math.Max(l1, l2);
            double darker = Math.Min(l1, l2);
            return (lighter + 0.05) / (darker + 0.05);
        }

        private static (byte R, byte G, byte B) ResolveRgb(Dictionary<string, XElement> entries, string key)
        {
            Assert.That(entries.ContainsKey(key), Is.True, $"Resource '{key}' not found in theme dictionary.");
            XElement element = entries[key];
            string rawValue = element.Name == _avaloniaNs + "Color"
                ? element.Value.Trim()
                : (string?)element.Attribute("Color") ?? string.Empty;

            Match staticRef = Regex.Match(rawValue, @"^\{StaticResource\s+([^\}\s]+)\}$");
            if (staticRef.Success)
            {
                return ResolveRgb(entries, staticRef.Groups[1].Value);
            }

            string hex = rawValue.TrimStart('#');
            if (hex.Length == 8)
            {
                hex = hex[2..];
            }

            Assert.That(hex.Length, Is.EqualTo(6), $"Expected 6- or 8-digit hex color for '{key}', got '{rawValue}'.");
            byte r = byte.Parse(hex[0..2], NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            byte g = byte.Parse(hex[2..4], NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            byte b = byte.Parse(hex[4..6], NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            return (r, g, b);
        }

        private static double RelativeLuminance(byte r, byte g, byte b)
        {
            double sr = Linearize(r / 255.0);
            double sg = Linearize(g / 255.0);
            double sb = Linearize(b / 255.0);
            return (0.2126 * sr) + (0.7152 * sg) + (0.0722 * sb);
        }

        private static double Linearize(double channel)
        {
            return channel <= 0.03928
                ? channel / 12.92
                : Math.Pow((channel + 0.055) / 1.055, 2.4);
        }
    }
}
