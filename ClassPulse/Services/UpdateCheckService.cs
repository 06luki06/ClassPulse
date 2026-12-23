using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Reflection;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace At.luki0606.ClassPulse.Services
{
    /// <summary>
    /// Checks the public GitHub Releases API for newer ClassPulse versions using <see cref="HttpClient"/>.
    /// Sends no user or student data and fails silently when offline or rate-limited.
    /// </summary>
    public sealed class UpdateCheckService : IUpdateCheckService
    {
        private static readonly Uri _defaultLatestReleaseApiUri = new("https://api.github.com/repos/06luki06/ClassPulse/releases/latest");
        private static readonly TimeSpan _requestTimeout = TimeSpan.FromSeconds(5);
        private static readonly HttpClient _sharedHttpClient = CreateDefaultHttpClient();

        private readonly HttpClient _httpClient;
        private readonly Uri _latestReleaseApiUri;

        /// <inheritdoc/>
        public string CurrentVersion { get; }

        /// <summary>
        /// Initializes a new instance using the shared <see cref="HttpClient"/> and the executing assembly's version.
        /// </summary>
        public UpdateCheckService()
            : this(_sharedHttpClient, ReadAssemblyVersion(typeof(UpdateCheckService).Assembly), _defaultLatestReleaseApiUri)
        {
        }

        /// <summary>
        /// Initializes a new instance with an explicit HTTP client, version and API endpoint, primarily for testing.
        /// </summary>
        /// <param name="httpClient">The HTTP client used for the read-only GET request.</param>
        /// <param name="currentVersion">The running version string to compare against.</param>
        /// <param name="latestReleaseApiUri">Optional override of the GitHub Releases API endpoint.</param>
        public UpdateCheckService(HttpClient httpClient, string currentVersion, Uri? latestReleaseApiUri = null)
        {
            ArgumentNullException.ThrowIfNull(httpClient);
            ArgumentException.ThrowIfNullOrWhiteSpace(currentVersion);

            _httpClient = httpClient;
            CurrentVersion = NormalizeVersionDisplay(currentVersion);
            _latestReleaseApiUri = latestReleaseApiUri ?? _defaultLatestReleaseApiUri;
        }

        /// <inheritdoc/>
        public async Task<UpdateInfo?> CheckForUpdateAsync(CancellationToken cancellationToken = default)
        {
            if (!TryParseSemanticVersion(CurrentVersion, out SemanticVersion currentSemVer) || currentSemVer.IsDevelopmentBuild)
            {
                return null;
            }

            try
            {
                using CancellationTokenSource timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                timeoutCts.CancelAfter(_requestTimeout);

                using HttpRequestMessage request = new(HttpMethod.Get, _latestReleaseApiUri);
                request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
                request.Headers.UserAgent.Add(new ProductInfoHeaderValue("ClassPulse", CurrentVersion));

                using HttpResponseMessage response = await _httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeoutCts.Token);
                if (!response.IsSuccessStatusCode)
                {
                    return null;
                }

                string json = await response.Content.ReadAsStringAsync(timeoutCts.Token);
                return ParseLatestReleaseResponse(json, currentSemVer);
            }
            catch (HttpRequestException)
            {
                return null;
            }
            catch (TaskCanceledException)
            {
                return null;
            }
            catch (JsonException)
            {
                return null;
            }
            catch (InvalidOperationException)
            {
                return null;
            }
        }

        /// <inheritdoc/>
        public bool OpenReleasePage(Uri releaseUrl)
        {
            ArgumentNullException.ThrowIfNull(releaseUrl);

            if (!IsTrustedReleaseUri(releaseUrl))
            {
                return false;
            }

            try
            {
                ProcessStartInfo startInfo = new(releaseUrl.AbsoluteUri)
                {
                    UseShellExecute = true
                };
                _ = Process.Start(startInfo);
                return true;
            }
            catch (Win32Exception)
            {
                return false;
            }
            catch (InvalidOperationException)
            {
                return false;
            }
        }

        /// <summary>
        /// Reads and normalizes the version string from an assembly's <see cref="AssemblyInformationalVersionAttribute"/> or assembly version.
        /// </summary>
        /// <param name="assembly">The assembly to inspect.</param>
        /// <returns>The normalized version string, or <c>0.0.0</c> if unavailable.</returns>
        public static string ReadAssemblyVersion(Assembly assembly)
        {
            ArgumentNullException.ThrowIfNull(assembly);

            AssemblyInformationalVersionAttribute? infoAttr = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>();
            if (infoAttr is not null && !string.IsNullOrWhiteSpace(infoAttr.InformationalVersion))
            {
                return NormalizeVersionDisplay(infoAttr.InformationalVersion);
            }

            Version? version = assembly.GetName().Version;
            if (version is not null)
            {
                int patch = version.Build >= 0 ? version.Build : 0;
                return string.Create(CultureInfo.InvariantCulture, $"{version.Major}.{version.Minor}.{patch}");
            }

            return "0.0.0";
        }

        /// <summary>
        /// Returns <see langword="true"/> when <paramref name="latestVersion"/> represents a newer release than <paramref name="currentVersion"/>.
        /// Development builds (<c>0.0.0</c>) always return <see langword="false"/>.
        /// </summary>
        /// <param name="currentVersion">The running version string.</param>
        /// <param name="latestVersion">The candidate release version or tag (e.g. <c>v1.2.0</c>).</param>
        /// <returns><see langword="true"/> if <paramref name="latestVersion"/> is newer; otherwise <see langword="false"/>.</returns>
        public static bool IsNewerVersion(string? currentVersion, string? latestVersion)
        {
            if (!TryParseSemanticVersion(currentVersion, out SemanticVersion current) || current.IsDevelopmentBuild)
            {
                return false;
            }

            if (!TryParseSemanticVersion(latestVersion, out SemanticVersion latest))
            {
                return false;
            }

            return latest.IsNewerThan(current);
        }

        private static UpdateInfo? ParseLatestReleaseResponse(string json, SemanticVersion currentSemVer)
        {
            using JsonDocument document = JsonDocument.Parse(json);
            JsonElement root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return null;
            }

            if (!root.TryGetProperty("tag_name", out JsonElement tagElement) || tagElement.ValueKind != JsonValueKind.String)
            {
                return null;
            }

            if (!root.TryGetProperty("html_url", out JsonElement urlElement) || urlElement.ValueKind != JsonValueKind.String)
            {
                return null;
            }

            string? tagName = tagElement.GetString();
            string? htmlUrl = urlElement.GetString();
            if (!TryParseSemanticVersion(tagName, out SemanticVersion latestSemVer) || !latestSemVer.IsNewerThan(currentSemVer))
            {
                return null;
            }

            if (!Uri.TryCreate(htmlUrl, UriKind.Absolute, out Uri? releaseUri) || !IsTrustedReleaseUri(releaseUri))
            {
                return null;
            }

            return new UpdateInfo(latestSemVer.ToDisplayString(), releaseUri);
        }

        private static bool IsTrustedReleaseUri(Uri uri)
        {
            return uri.IsAbsoluteUri
                && string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)
                && string.Equals(uri.Host, "github.com", StringComparison.OrdinalIgnoreCase);
        }

        private static string NormalizeVersionDisplay(string rawVersion)
        {
            string trimmed = rawVersion.Trim();
            if (trimmed.StartsWith('v') || trimmed.StartsWith('V'))
            {
                trimmed = trimmed[1..];
            }

            int plusIndex = trimmed.IndexOf('+', StringComparison.Ordinal);
            if (plusIndex >= 0)
            {
                trimmed = trimmed[..plusIndex];
            }

            return trimmed;
        }

        private static bool TryParseSemanticVersion(string? raw, out SemanticVersion result)
        {
            result = default;
            if (string.IsNullOrWhiteSpace(raw))
            {
                return false;
            }

            string normalized = NormalizeVersionDisplay(raw);
            string corePart = normalized;
            string? prerelease = null;

            int dashIndex = normalized.IndexOf('-', StringComparison.Ordinal);
            if (dashIndex >= 0)
            {
                corePart = normalized[..dashIndex];
                prerelease = normalized[(dashIndex + 1)..];
                if (string.IsNullOrWhiteSpace(prerelease))
                {
                    return false;
                }
            }

            string[] parts = corePart.Split('.');
            if (parts.Length is < 2 or > 3)
            {
                return false;
            }

            if (!int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out int major)
                || !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out int minor))
            {
                return false;
            }

            int patch = 0;
            if (parts.Length == 3 && !int.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out patch))
            {
                return false;
            }

            result = new SemanticVersion(major, minor, patch, prerelease);
            return true;
        }

        private static HttpClient CreateDefaultHttpClient()
        {
            return new HttpClient
            {
                Timeout = _requestTimeout
            };
        }

        private readonly record struct SemanticVersion(int Major, int Minor, int Patch, string? Prerelease)
        {
            public bool IsDevelopmentBuild => Major == 0 && Minor == 0 && Patch == 0;

            public bool IsNewerThan(SemanticVersion other)
            {
                if (Major != other.Major)
                {
                    return Major > other.Major;
                }

                if (Minor != other.Minor)
                {
                    return Minor > other.Minor;
                }

                if (Patch != other.Patch)
                {
                    return Patch > other.Patch;
                }

                // A stable release is newer than a prerelease of the same version.
                return Prerelease is null && other.Prerelease is not null;
            }

            public string ToDisplayString()
            {
                string core = string.Create(CultureInfo.InvariantCulture, $"{Major}.{Minor}.{Patch}");
                return Prerelease is null ? core : $"{core}-{Prerelease}";
            }
        }
    }
}
