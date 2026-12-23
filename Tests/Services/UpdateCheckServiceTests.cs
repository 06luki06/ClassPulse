using At.luki0606.ClassPulse.Services;
using System.Net;
using System.Security.Cryptography;
using System.Text;

namespace At.luki0606.ClassPulse.Tests.Services
{
    [TestFixture]
    internal sealed class UpdateCheckServiceTests
    {
        private const string _releaseUrl = "https://github.com/06luki06/ClassPulse/releases/tag/v1.2.0";

        [TestCase("1.0.0", "v1.1.0", true)]
        [TestCase("1.0.0", "1.1.0", true)]
        [TestCase("1.0.0+abc1234", "v1.0.1", true)]
        [TestCase("1.1.0-rc.1", "v1.1.0", true)]
        [TestCase("1.1.0", "v1.1.0", false)]
        [TestCase("1.2.0", "v1.1.0", false)]
        [TestCase("1.1.0", "v1.1.0-rc.1", false)]
        [TestCase("0.0.0", "v1.0.0", false)]
        [TestCase("1.0.0", "not-a-version", false)]
        [TestCase("1.0.0", "", false)]
        public void IsNewerVersion_ComparesSemanticVersionsCorrectly(string currentVersion, string latestVersion, bool expected)
        {
            bool result = UpdateCheckService.IsNewerVersion(currentVersion, latestVersion);

            Assert.That(result, Is.EqualTo(expected));
        }

        [Test]
        public async Task CheckForUpdateAsync_WhenNewerReleaseExists_ReturnsUpdateInfo()
        {
            StubHttpMessageHandler handler = new(_ => CreateJsonResponse(HttpStatusCode.OK, $$"""{"tag_name":"v1.2.0","html_url":"{{_releaseUrl}}"}"""));
            using HttpClient httpClient = new(handler);
            UpdateCheckService service = new(httpClient, "1.1.0");

            UpdateInfo? result = await service.CheckForUpdateAsync();

            Assert.That(result, Is.Not.Null);
            Assert.Multiple(() =>
            {
                Assert.That(result!.LatestVersion, Is.EqualTo("1.2.0"));
                Assert.That(result.ReleaseUrl, Is.EqualTo(new Uri(_releaseUrl)));
                Assert.That(handler.RequestCount, Is.EqualTo(1));
                Assert.That(handler.LastRequest?.Method, Is.EqualTo(HttpMethod.Get));
            });
        }

        [Test]
        public async Task CheckForUpdateAsync_WhenAlreadyLatest_ReturnsNull()
        {
            StubHttpMessageHandler handler = new(_ => CreateJsonResponse(HttpStatusCode.OK, $$"""{"tag_name":"v1.2.0","html_url":"{{_releaseUrl}}"}"""));
            using HttpClient httpClient = new(handler);
            UpdateCheckService service = new(httpClient, "1.2.0");

            UpdateInfo? result = await service.CheckForUpdateAsync();

            Assert.That(result, Is.Null);
        }

        [Test]
        public async Task CheckForUpdateAsync_WhenDevelopmentBuild_SkipsRequestAndReturnsNull()
        {
            StubHttpMessageHandler handler = new(_ => CreateJsonResponse(HttpStatusCode.OK, $$"""{"tag_name":"v1.2.0","html_url":"{{_releaseUrl}}"}"""));
            using HttpClient httpClient = new(handler);
            UpdateCheckService service = new(httpClient, "0.0.0");

            UpdateInfo? result = await service.CheckForUpdateAsync();

            Assert.Multiple(() =>
            {
                Assert.That(result, Is.Null);
                Assert.That(handler.RequestCount, Is.EqualTo(0));
            });
        }

        [TestCase(HttpStatusCode.Forbidden)]
        [TestCase(HttpStatusCode.NotFound)]
        [TestCase(HttpStatusCode.InternalServerError)]
        public async Task CheckForUpdateAsync_WhenHttpErrorReturned_ReturnsNullSilently(HttpStatusCode statusCode)
        {
            StubHttpMessageHandler handler = new(_ => new HttpResponseMessage(statusCode));
            using HttpClient httpClient = new(handler);
            UpdateCheckService service = new(httpClient, "1.0.0");

            UpdateInfo? result = await service.CheckForUpdateAsync();

            Assert.That(result, Is.Null);
        }

        [Test]
        public async Task CheckForUpdateAsync_WhenOffline_ReturnsNullSilently()
        {
            StubHttpMessageHandler handler = new(_ => throw new HttpRequestException("No network"));
            using HttpClient httpClient = new(handler);
            UpdateCheckService service = new(httpClient, "1.0.0");

            UpdateInfo? result = await service.CheckForUpdateAsync();

            Assert.That(result, Is.Null);
        }

        [Test]
        public async Task CheckForUpdateAsync_WhenRequestTimesOut_ReturnsNullSilently()
        {
            StubHttpMessageHandler handler = new(_ => throw new TaskCanceledException("Timed out"));
            using HttpClient httpClient = new(handler);
            UpdateCheckService service = new(httpClient, "1.0.0");

            UpdateInfo? result = await service.CheckForUpdateAsync();

            Assert.That(result, Is.Null);
        }

        [TestCase("{ invalid json")]
        [TestCase("""{"tag_name":"v1.2.0","html_url":"http://github.com/06luki06/ClassPulse/releases/tag/v1.2.0"}""")]
        [TestCase("""{"tag_name":"v1.2.0","html_url":"https://evil.example.com/release"}""")]
        [TestCase("""{"tag_name":"invalid","html_url":"https://github.com/06luki06/ClassPulse/releases/tag/v1.2.0"}""")]
        public async Task CheckForUpdateAsync_WhenResponseInvalidOrUntrusted_ReturnsNull(string payload)
        {
            StubHttpMessageHandler handler = new(_ => CreateJsonResponse(HttpStatusCode.OK, payload));
            using HttpClient httpClient = new(handler);
            UpdateCheckService service = new(httpClient, "1.0.0");

            UpdateInfo? result = await service.CheckForUpdateAsync();

            Assert.That(result, Is.Null);
        }

        [TestCase("http://github.com/06luki06/ClassPulse/releases/tag/v1.2.0")]
        [TestCase("https://example.com/release")]
        public void OpenReleasePage_WithUntrustedUrl_ReturnsFalse(string url)
        {
            using HttpClient httpClient = new(new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)));
            UpdateCheckService service = new(httpClient, "1.0.0");

            bool opened = service.OpenReleasePage(new Uri(url));

            Assert.That(opened, Is.False);
        }

        [Test]
        public void CurrentVersion_NormalizesLeadingVAndBuildMetadata()
        {
            using HttpClient httpClient = new(new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)));
            UpdateCheckService service = new(httpClient, "v1.2.3+abc1234");

            Assert.That(service.CurrentVersion, Is.EqualTo("1.2.3"));
        }

        [Test]
        public async Task CheckForUpdateAsync_WhenInstallerAndChecksumAssetsPresent_PopulatesAssetUrls()
        {
            const string installerUrl = "https://github.com/06luki06/ClassPulse/releases/download/v1.2.0/ClassPulse_Setup_1.2.0+abc1234.exe";
            const string checksumUrl = "https://github.com/06luki06/ClassPulse/releases/download/v1.2.0/ClassPulse_Setup_1.2.0+abc1234.exe.sha256";
            string payload = $$"""
            {
                "tag_name": "v1.2.0",
                "html_url": "{{_releaseUrl}}",
                "assets": [
                    { "name": "ClassPulse_Setup_1.2.0+abc1234.exe", "browser_download_url": "{{installerUrl}}" },
                    { "name": "ClassPulse_Setup_1.2.0+abc1234.exe.sha256", "browser_download_url": "{{checksumUrl}}" }
                ]
            }
            """;

            StubHttpMessageHandler handler = new(_ => CreateJsonResponse(HttpStatusCode.OK, payload));
            using HttpClient httpClient = new(handler);
            UpdateCheckService service = new(httpClient, "1.1.0");

            UpdateInfo? result = await service.CheckForUpdateAsync();

            Assert.That(result, Is.Not.Null);
            Assert.Multiple(() =>
            {
                Assert.That(result!.InstallerDownloadUrl, Is.EqualTo(new Uri(installerUrl)));
                Assert.That(result.ChecksumDownloadUrl, Is.EqualTo(new Uri(checksumUrl)));
                Assert.That(result.InstallerFileName, Is.EqualTo("ClassPulse_Setup_1.2.0+abc1234.exe"));
            });
        }

        [Test]
        public async Task CheckForUpdateAsync_WhenAssetUrlUntrusted_IgnoresAssetUrl()
        {
            string payload = $$"""
            {
                "tag_name": "v1.2.0",
                "html_url": "{{_releaseUrl}}",
                "assets": [
                    { "name": "ClassPulse_Setup_1.2.0+abc1234.exe", "browser_download_url": "https://evil.example.com/ClassPulse_Setup_1.2.0+abc1234.exe" }
                ]
            }
            """;

            StubHttpMessageHandler handler = new(_ => CreateJsonResponse(HttpStatusCode.OK, payload));
            using HttpClient httpClient = new(handler);
            UpdateCheckService service = new(httpClient, "1.1.0");

            UpdateInfo? result = await service.CheckForUpdateAsync();

            Assert.That(result, Is.Not.Null);
            Assert.That(result!.InstallerDownloadUrl, Is.Null);
        }

        [Test]
        public async Task DownloadUpdateAsync_WhenChecksumMatches_SavesInstallerAndReportsProgress()
        {
            byte[] installerBytes = Encoding.UTF8.GetBytes("fake-installer-binary-content");
            string expectedHash = Convert.ToHexStringLower(SHA256.HashData(installerBytes));
            Uri installerUri = new("https://github.com/06luki06/ClassPulse/releases/download/v1.2.0/ClassPulse_Setup_1.2.0+abc1234.exe");
            Uri checksumUri = new("https://github.com/06luki06/ClassPulse/releases/download/v1.2.0/ClassPulse_Setup_1.2.0+abc1234.exe.sha256");

            string tempDir = Path.Combine(Path.GetTempPath(), $"update_test_{Guid.NewGuid():N}");
            try
            {
                StubHttpMessageHandler handler = new(request =>
                {
                    if (request.RequestUri == checksumUri)
                    {
                        return new HttpResponseMessage(HttpStatusCode.OK)
                        {
                            Content = new StringContent($"{expectedHash}  ClassPulse_Setup_1.2.0+abc1234.exe", Encoding.UTF8, "text/plain")
                        };
                    }

                    return new HttpResponseMessage(HttpStatusCode.OK)
                    {
                        Content = new ByteArrayContent(installerBytes)
                    };
                });

                using HttpClient httpClient = new(handler);
                UpdateCheckService service = new(httpClient, "1.1.0", downloadDirectory: tempDir);
                UpdateInfo update = new("1.2.0", new Uri(_releaseUrl), installerUri, checksumUri, "ClassPulse_Setup_1.2.0+abc1234.exe");
                List<double> reported = [];
                Progress<double> progress = new(reported.Add);

                string? downloadedPath = await service.DownloadUpdateAsync(update, progress);

                Assert.That(downloadedPath, Is.Not.Null);
                Assert.That(File.Exists(downloadedPath), Is.True);
                Assert.That(await File.ReadAllBytesAsync(downloadedPath!), Is.EqualTo(installerBytes));
            }
            finally
            {
                if (Directory.Exists(tempDir))
                {
                    Directory.Delete(tempDir, recursive: true);
                }
            }
        }

        [Test]
        public async Task DownloadUpdateAsync_WhenChecksumMismatches_DeletesFileAndReturnsNull()
        {
            byte[] installerBytes = Encoding.UTF8.GetBytes("tampered-binary");
            string wrongHash = new('0', 64);
            Uri installerUri = new("https://github.com/06luki06/ClassPulse/releases/download/v1.2.0/ClassPulse_Setup_1.2.0+abc1234.exe");
            Uri checksumUri = new("https://github.com/06luki06/ClassPulse/releases/download/v1.2.0/ClassPulse_Setup_1.2.0+abc1234.exe.sha256");

            string tempDir = Path.Combine(Path.GetTempPath(), $"update_test_{Guid.NewGuid():N}");
            try
            {
                StubHttpMessageHandler handler = new(request =>
                {
                    if (request.RequestUri == checksumUri)
                    {
                        return new HttpResponseMessage(HttpStatusCode.OK)
                        {
                            Content = new StringContent($"{wrongHash}  ClassPulse_Setup_1.2.0+abc1234.exe", Encoding.UTF8, "text/plain")
                        };
                    }

                    return new HttpResponseMessage(HttpStatusCode.OK)
                    {
                        Content = new ByteArrayContent(installerBytes)
                    };
                });

                using HttpClient httpClient = new(handler);
                UpdateCheckService service = new(httpClient, "1.1.0", downloadDirectory: tempDir);
                UpdateInfo update = new("1.2.0", new Uri(_releaseUrl), installerUri, checksumUri, "ClassPulse_Setup_1.2.0+abc1234.exe");

                string? downloadedPath = await service.DownloadUpdateAsync(update);

                Assert.That(downloadedPath, Is.Null);
                Assert.That(Directory.GetFiles(tempDir), Is.Empty);
            }
            finally
            {
                if (Directory.Exists(tempDir))
                {
                    Directory.Delete(tempDir, recursive: true);
                }
            }
        }

        [Test]
        public async Task DownloadUpdateAsync_WithUntrustedDownloadUrl_ReturnsNullWithoutRequest()
        {
            StubHttpMessageHandler handler = new(_ => new HttpResponseMessage(HttpStatusCode.OK));
            using HttpClient httpClient = new(handler);
            UpdateCheckService service = new(httpClient, "1.1.0");
            UpdateInfo update = new(
                "1.2.0",
                new Uri(_releaseUrl),
                new Uri("https://evil.example.com/ClassPulse_Setup_1.2.0.exe"),
                null,
                "ClassPulse_Setup_1.2.0.exe");

            string? downloadedPath = await service.DownloadUpdateAsync(update);

            Assert.Multiple(() =>
            {
                Assert.That(downloadedPath, Is.Null);
                Assert.That(handler.RequestCount, Is.EqualTo(0));
            });
        }

        [TestCase("")]
        [TestCase(@"C:\nonexistent\ClassPulse_Setup_1.2.0.exe")]
        [TestCase(@"C:\Windows\notepad.txt")]
        public void LaunchInstaller_WithInvalidPath_ReturnsFalse(string path)
        {
            using HttpClient httpClient = new(new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)));
            UpdateCheckService service = new(httpClient, "1.1.0");

            Assert.That(service.LaunchInstaller(path), Is.False);
        }

        private static HttpResponseMessage CreateJsonResponse(HttpStatusCode statusCode, string json)
        {
            return new HttpResponseMessage(statusCode)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            };
        }

        private sealed class StubHttpMessageHandler : HttpMessageHandler
        {
            private readonly Func<HttpRequestMessage, HttpResponseMessage> _responder;

            public int RequestCount { get; private set; }
            public HttpRequestMessage? LastRequest { get; private set; }

            public StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> responder)
            {
                _responder = responder;
            }

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                RequestCount++;
                LastRequest = request;
                return Task.FromResult(_responder(request));
            }
        }
    }
}
