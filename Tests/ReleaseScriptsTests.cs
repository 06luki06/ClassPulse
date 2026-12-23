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
        public void BuildScript_Always_SupportsVersionParameterWithProjectFallback()
        {
            string script = ReadRepositoryFile("build.ps1");

            Assert.Multiple(() =>
            {
                Assert.That(script, Does.Contain("[string]$Version"));
                Assert.That(script, Does.Contain(@"$Version = dotnet msbuild ClassPulse\ClassPulse.csproj -getProperty:Version"));
                Assert.That(script, Does.Contain("$commit = git rev-parse --short HEAD"));
                Assert.That(script, Does.Contain("\"-p:Version=$Version\""));
                Assert.That(script, Does.Contain("iscc.exe \"/DMyAppVersion=$Version\" \"/DMyAppCommit=$commit\" ClassPulseSetup.iss"));
            });
        }

        [Test]
        public void ProjectFile_Always_SetsDevelopmentFallbackVersion()
        {
            XDocument project = XDocument.Parse(ReadRepositoryFile(@"ClassPulse\ClassPulse.csproj"));
            string? version = project.Descendants("Version").FirstOrDefault()?.Value;

            Assert.That(version, Is.EqualTo("0.0.0"));
        }

        [Test]
        public void ReleaseWorkflow_Always_ValidatesTagRunsChecksBuildsInstallerAndPublishesRelease()
        {
            string workflow = ReadRepositoryFile(@".github\workflows\release.yml");

            Assert.Multiple(() =>
            {
                Assert.That(workflow, Does.Contain("'v*.*.*'"));
                Assert.That(workflow, Does.Contain("runs-on: windows-latest"));
                Assert.That(workflow, Does.Contain("dotnet restore ClassPulse.slnx"));
                Assert.That(workflow, Does.Contain("dotnet format whitespace ClassPulse.slnx --verify-no-changes --no-restore"));
                Assert.That(workflow, Does.Contain("dotnet build ClassPulse.slnx -c Release --no-restore"));
                Assert.That(workflow, Does.Contain("dotnet test ClassPulse.slnx -c Release --no-build"));
                Assert.That(workflow, Does.Contain(@".\build.ps1 -Version $env:VERSION"));
                Assert.That(workflow, Does.Contain("Get-FileHash -LiteralPath $installer -Algorithm SHA256"));
                Assert.That(workflow, Does.Contain("$checksumFile = \"$installer.sha256\""));
                Assert.That(workflow, Does.Contain("--generate-notes"));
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
