using At.luki0606.ClassPulse.Services;
using System.Net;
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
