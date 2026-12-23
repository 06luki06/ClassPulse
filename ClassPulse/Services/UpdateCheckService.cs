using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace At.luki0606.ClassPulse.Services
{
    /// <summary>
    /// Checks the public GitHub Releases API for newer ClassPulse versions, downloads and verifies update installers using <see cref="HttpClient"/>.
    /// Sends no user or student data and fails silently on startup checks when offline or rate-limited.
    /// </summary>
    public sealed class UpdateCheckService : IUpdateCheckService
    {
        private static readonly Uri _defaultLatestReleaseApiUri = new("https://api.github.com/repos/06luki06/ClassPulse/releases/latest");
        private static readonly TimeSpan _checkTimeout = TimeSpan.FromSeconds(5);
        private static readonly TimeSpan _checksumTimeout = TimeSpan.FromSeconds(15);
        private static readonly TimeSpan _downloadTimeout = TimeSpan.FromMinutes(5);
        private static readonly HttpClient _sharedHttpClient = CreateDefaultHttpClient();

        private const string _trustedDownloadPathPrefix = "/06luki06/ClassPulse/releases/download/";
        private const string _installerNamePrefix = "ClassPulse_Setup_";

        private readonly HttpClient _httpClient;
        private readonly Uri _latestReleaseApiUri;
        private readonly string _downloadDirectory;

        /// <inheritdoc/>
        public string CurrentVersion { get; }

        /// <summary>
        /// Initializes a new instance using the shared <see cref="HttpClient"/> and the executing assembly's version.
        /// </summary>
        public UpdateCheckService()
            : this(
                _sharedHttpClient,
                ReadAssemblyVersion(typeof(UpdateCheckService).Assembly),
                _defaultLatestReleaseApiUri,
                Path.Combine(Path.GetTempPath(), "ClassPulseUpdates"))
        {
        }

        /// <summary>
        /// Initializes a new instance with an explicit HTTP client, version, API endpoint and download directory, primarily for testing.
        /// </summary>
        /// <param name="httpClient">The HTTP client used for read-only GET requests.</param>
        /// <param name="currentVersion">The running version string to compare against.</param>
        /// <param name="latestReleaseApiUri">Optional override of the GitHub Releases API endpoint.</param>
        /// <param name="downloadDirectory">Optional directory where downloaded installers are saved.</param>
        public UpdateCheckService(
            HttpClient httpClient,
            string currentVersion,
            Uri? latestReleaseApiUri = null,
            string? downloadDirectory = null)
        {
            ArgumentNullException.ThrowIfNull(httpClient);
            ArgumentException.ThrowIfNullOrWhiteSpace(currentVersion);

            _httpClient = httpClient;
            CurrentVersion = NormalizeVersionDisplay(currentVersion);
            _latestReleaseApiUri = latestReleaseApiUri ?? _defaultLatestReleaseApiUri;
            _downloadDirectory = string.IsNullOrWhiteSpace(downloadDirectory)
                ? Path.Combine(Path.GetTempPath(), "ClassPulseUpdates")
                : downloadDirectory;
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
                timeoutCts.CancelAfter(_checkTimeout);

                using HttpRequestMessage request = CreateGitHubRequest(_latestReleaseApiUri, "application/vnd.github+json");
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
        public async Task<string?> DownloadUpdateAsync(
            UpdateInfo update,
            IProgress<double>? progress = null,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(update);

            if (update.InstallerDownloadUrl is null || !IsTrustedDownloadUri(update.InstallerDownloadUrl))
            {
                return null;
            }

            if (update.ChecksumDownloadUrl is not null && !IsTrustedDownloadUri(update.ChecksumDownloadUrl))
            {
                return null;
            }

            string? safeFileName = SanitizeInstallerFileName(update.InstallerFileName);
            if (safeFileName is null)
            {
                return null;
            }

            string targetPath = Path.Combine(_downloadDirectory, safeFileName);
            string tempPath = $"{targetPath}.{Guid.NewGuid():N}.part";

            try
            {
                Directory.CreateDirectory(_downloadDirectory);

                string? expectedHash = null;
                if (update.ChecksumDownloadUrl is not null)
                {
                    expectedHash = await DownloadExpectedSha256Async(update.ChecksumDownloadUrl, cancellationToken);
                    if (expectedHash is null)
                    {
                        return null;
                    }
                }

                using CancellationTokenSource timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                timeoutCts.CancelAfter(_downloadTimeout);

                using HttpRequestMessage request = CreateGitHubRequest(update.InstallerDownloadUrl, "application/octet-stream");
                using HttpResponseMessage response = await _httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeoutCts.Token);
                if (!response.IsSuccessStatusCode)
                {
                    return null;
                }

                long? totalBytes = response.Content.Headers.ContentLength;
                await using (Stream contentStream = await response.Content.ReadAsStreamAsync(timeoutCts.Token))
                await using (FileStream fileStream = new(tempPath, FileMode.Create, FileAccess.Write, FileShare.None, 81920, useAsync: true))
                {
                    byte[] buffer = new byte[81920];
                    long bytesReadTotal = 0;
                    int bytesRead;

                    while ((bytesRead = await contentStream.ReadAsync(buffer, timeoutCts.Token)) > 0)
                    {
                        await fileStream.WriteAsync(buffer.AsMemory(0, bytesRead), timeoutCts.Token);
                        bytesReadTotal += bytesRead;

                        if (totalBytes is > 0)
                        {
                            double fraction = Math.Clamp((double)bytesReadTotal / totalBytes.Value, 0.0, 1.0);
                            progress?.Report(fraction);
                        }
                    }
                }

                if (expectedHash is not null)
                {
                    string actualHash = await ComputeFileSha256Async(tempPath, cancellationToken);
                    if (!string.Equals(actualHash, expectedHash, StringComparison.OrdinalIgnoreCase))
                    {
                        TryDeleteFile(tempPath);
                        return null;
                    }
                }

                File.Move(tempPath, targetPath, overwrite: true);
                progress?.Report(1.0);
                return targetPath;
            }
            catch (HttpRequestException)
            {
                TryDeleteFile(tempPath);
                return null;
            }
            catch (TaskCanceledException)
            {
                TryDeleteFile(tempPath);
                return null;
            }
            catch (IOException)
            {
                TryDeleteFile(tempPath);
                return null;
            }
            catch (UnauthorizedAccessException)
            {
                TryDeleteFile(tempPath);
                return null;
            }
            catch (InvalidOperationException)
            {
                TryDeleteFile(tempPath);
                return null;
            }
        }

        /// <inheritdoc/>
        public bool LaunchInstaller(string installerPath)
        {
            if (string.IsNullOrWhiteSpace(installerPath)
                || !installerPath.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
                || !File.Exists(installerPath))
            {
                return false;
            }

            try
            {
                ProcessStartInfo startInfo = new(installerPath)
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

        private HttpRequestMessage CreateGitHubRequest(Uri uri, string acceptMediaType)
        {
            HttpRequestMessage request = new(HttpMethod.Get, uri);
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue(acceptMediaType));
            request.Headers.UserAgent.Add(new ProductInfoHeaderValue("ClassPulse", CurrentVersion));
            return request;
        }

        private async Task<string?> DownloadExpectedSha256Async(Uri checksumUrl, CancellationToken cancellationToken)
        {
            using CancellationTokenSource timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeoutCts.CancelAfter(_checksumTimeout);

            using HttpRequestMessage request = CreateGitHubRequest(checksumUrl, "text/plain");
            using HttpResponseMessage response = await _httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeoutCts.Token);
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            string content = await response.Content.ReadAsStringAsync(timeoutCts.Token);
            return ParseSha256Text(content);
        }

        private static string? ParseSha256Text(string? content)
        {
            if (string.IsNullOrWhiteSpace(content))
            {
                return null;
            }

            string[] tokens = content.Trim().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            if (tokens.Length == 0)
            {
                return null;
            }

            string candidate = tokens[0];
            if (candidate.Length != 64 || !candidate.All(Uri.IsHexDigit))
            {
                return null;
            }

            return candidate;
        }

        private static async Task<string> ComputeFileSha256Async(string filePath, CancellationToken cancellationToken)
        {
            await using FileStream stream = new(filePath, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true);
            byte[] hashBytes = await SHA256.HashDataAsync(stream, cancellationToken);
            return Convert.ToHexStringLower(hashBytes);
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

            (Uri? installerUrl, Uri? checksumUrl, string? installerFileName) = ParseReleaseAssets(root);
            return new UpdateInfo(latestSemVer.ToDisplayString(), releaseUri, installerUrl, checksumUrl, installerFileName);
        }

        private static (Uri? InstallerUrl, Uri? ChecksumUrl, string? InstallerFileName) ParseReleaseAssets(JsonElement root)
        {
            if (!root.TryGetProperty("assets", out JsonElement assetsElement) || assetsElement.ValueKind != JsonValueKind.Array)
            {
                return (null, null, null);
            }

            Uri? installerUrl = null;
            string? installerFileName = null;
            Uri? checksumUrl = null;

            foreach (JsonElement asset in assetsElement.EnumerateArray())
            {
                if (asset.ValueKind != JsonValueKind.Object)
                {
                    continue;
                }

                if (!asset.TryGetProperty("name", out JsonElement nameElement) || nameElement.ValueKind != JsonValueKind.String)
                {
                    continue;
                }

                if (!asset.TryGetProperty("browser_download_url", out JsonElement downloadElement) || downloadElement.ValueKind != JsonValueKind.String)
                {
                    continue;
                }

                string? name = nameElement.GetString();
                string? downloadUrlRaw = downloadElement.GetString();
                if (!Uri.TryCreate(downloadUrlRaw, UriKind.Absolute, out Uri? downloadUri) || !IsTrustedDownloadUri(downloadUri))
                {
                    continue;
                }

                if (installerUrl is null)
                {
                    string? sanitized = SanitizeInstallerFileName(name);
                    if (sanitized is not null)
                    {
                        installerUrl = downloadUri;
                        installerFileName = sanitized;
                    }
                }
            }

            if (installerFileName is not null)
            {
                string expectedChecksumName = $"{installerFileName}.sha256";
                foreach (JsonElement asset in assetsElement.EnumerateArray())
                {
                    if (asset.ValueKind != JsonValueKind.Object
                        || !asset.TryGetProperty("name", out JsonElement nameElement)
                        || nameElement.ValueKind != JsonValueKind.String
                        || !asset.TryGetProperty("browser_download_url", out JsonElement downloadElement)
                        || downloadElement.ValueKind != JsonValueKind.String)
                    {
                        continue;
                    }

                    string? name = nameElement.GetString();
                    string? downloadUrlRaw = downloadElement.GetString();
                    if (string.Equals(name, expectedChecksumName, StringComparison.OrdinalIgnoreCase)
                        && Uri.TryCreate(downloadUrlRaw, UriKind.Absolute, out Uri? downloadUri)
                        && IsTrustedDownloadUri(downloadUri))
                    {
                        checksumUrl = downloadUri;
                        break;
                    }
                }
            }

            return (installerUrl, checksumUrl, installerFileName);
        }

        private static string? SanitizeInstallerFileName(string? fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName))
            {
                return null;
            }

            string trimmed = fileName.Trim();
            if (trimmed.Contains('/', StringComparison.Ordinal)
                || trimmed.Contains('\\', StringComparison.Ordinal)
                || trimmed.Contains("..", StringComparison.Ordinal))
            {
                return null;
            }

            string leaf = Path.GetFileName(trimmed);
            if (!string.Equals(leaf, trimmed, StringComparison.Ordinal)
                || !leaf.StartsWith(_installerNamePrefix, StringComparison.OrdinalIgnoreCase)
                || !leaf.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            return leaf;
        }

        private static bool IsTrustedReleaseUri(Uri uri)
        {
            return uri.IsAbsoluteUri
                && string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)
                && string.Equals(uri.Host, "github.com", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsTrustedDownloadUri(Uri uri)
        {
            return IsTrustedReleaseUri(uri)
                && uri.AbsolutePath.StartsWith(_trustedDownloadPathPrefix, StringComparison.OrdinalIgnoreCase);
        }

        private static void TryDeleteFile(string path)
        {
            try
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
            catch (IOException)
            {
                // Best-effort cleanup of partial or unverified download.
            }
            catch (UnauthorizedAccessException)
            {
                // Best-effort cleanup of partial or unverified download.
            }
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
                Timeout = Timeout.InfiniteTimeSpan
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
