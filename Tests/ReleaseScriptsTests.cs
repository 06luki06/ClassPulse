using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace At.luki0606.ClassPulse.Tests
{
    [TestFixture]
    internal sealed class ReleaseScriptsTests
    {
        private static string ReadRepositoryFile(string fileName)
        {
            DirectoryInfo? directory = new(TestContext.CurrentContext.TestDirectory);
            while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "ClassPulse.slnx")))
            {
                directory = directory.Parent;
            }

            Assert.That(directory, Is.Not.Null, "Repository root not found.");
            return File.ReadAllText(Path.Combine(directory!.FullName, fileName));
        }

        [Test]
        public void SetupScript_Always_DoesNotDefineVersion()
        {
            string script = ReadRepositoryFile("ClassPulseSetup.iss");

            Assert.That(Regex.IsMatch(script, @"^\s*#define\s+MyAppVersion\b", RegexOptions.Multiline), Is.False);
        }

        [Test]
        public void SetupScript_WithoutVersion_StopsCompilation()
        {
            string script = ReadRepositoryFile("ClassPulseSetup.iss");

            Assert.That(Regex.IsMatch(script, @"^\s*#ifndef\s+MyAppVersion\s*\r?\n\s*#error\b", RegexOptions.Multiline), Is.True);
        }

        [Test]
        public void SetupScript_WithoutCommit_StopsCompilation()
        {
            string script = ReadRepositoryFile("ClassPulseSetup.iss");

            Assert.That(Regex.IsMatch(script, @"^\s*#ifndef\s+MyAppCommit\s*\r?\n\s*#error\b", RegexOptions.Multiline), Is.True);
        }

        [Test]
        public void SetupScript_Always_AddsCommitToVersionAndFileName()
        {
            string script = ReadRepositoryFile("ClassPulseSetup.iss");

            Assert.Multiple(() =>
            {
                Assert.That(script, Does.Contain("#define MyAppFullVersion MyAppVersion + \"+\" + MyAppCommit"));
                Assert.That(script, Does.Contain("AppVersion={#MyAppFullVersion}"));
                Assert.That(script, Does.Contain("OutputBaseFilename=ClassPulse_Setup_{#MyAppFullVersion}"));
            });
        }

        [Test]
        public void SetupScript_Always_PackagesOutputOfProjectTargetFramework()
        {
            string project = ReadRepositoryFile(@"ClassPulse\ClassPulse.csproj");
            string script = ReadRepositoryFile("ClassPulseSetup.iss");

            string targetFramework = Regex.Match(project, "<TargetFramework>(.+)</TargetFramework>").Groups[1].Value;

            Assert.That(script, Does.Contain($@"\ClassPulse\bin\Release\{targetFramework}\win-x64\publish"));
        }

        [Test]
        public void BuildScript_Always_PassesVersionFromProjectToInstaller()
        {
            string script = ReadRepositoryFile("build.ps1");

            Assert.Multiple(() =>
            {
                Assert.That(script, Does.Contain(@"$version = dotnet msbuild ClassPulse\ClassPulse.csproj -getProperty:Version"));
                Assert.That(script, Does.Contain("$commit = git rev-parse --short HEAD"));
                Assert.That(script, Does.Contain("iscc.exe \"/DMyAppVersion=$version\" \"/DMyAppCommit=$commit\" ClassPulseSetup.iss"));
            });
        }

        [TestCase("AvaloniaUI.DiagnosticsSupport")]
        [TestCase("HotAvalonia")]
        [TestCase("Avalonia.Markup.Xaml.Loader")]
        public void ProjectFile_DevelopmentPackages_AreRestrictedToDebugAndNotForcedIntoPublish(string packageId)
        {
            XDocument project = XDocument.Parse(ReadRepositoryFile(@"ClassPulse\ClassPulse.csproj"));
            XElement? packageRef = project
                .Descendants("PackageReference")
                .FirstOrDefault(e => string.Equals((string?)e.Attribute("Include"), packageId, StringComparison.Ordinal));

            Assert.That(packageRef, Is.Not.Null, $"PackageReference '{packageId}' not found.");
            string? itemCondition = (string?)packageRef!.Attribute("Condition");
            string? groupCondition = (string?)packageRef.Parent?.Attribute("Condition");
            bool isDebugOnly =
                string.Equals(itemCondition, "'$(Configuration)' == 'Debug'", StringComparison.Ordinal) ||
                string.Equals(groupCondition, "'$(Configuration)' == 'Debug'", StringComparison.Ordinal);

            Assert.Multiple(() =>
            {
                Assert.That(isDebugOnly, Is.True, $"Package '{packageId}' must be restricted to Debug.");
                Assert.That((string?)packageRef.Attribute("Publish"), Is.Null, $"Package '{packageId}' must not set Publish.");
            });
        }
    }
}
