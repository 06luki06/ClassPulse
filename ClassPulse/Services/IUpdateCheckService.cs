using System;
using System.Threading;
using System.Threading.Tasks;

namespace At.luki0606.ClassPulse.Services
{
    /// <summary>
    /// Describes an available application update from GitHub Releases.
    /// </summary>
    /// <param name="LatestVersion">The version string of the latest release without a leading <c>v</c>.</param>
    /// <param name="ReleaseUrl">The HTTPS URL of the GitHub Release page.</param>
    /// <param name="InstallerDownloadUrl">The trusted HTTPS download URL of the Windows installer asset, or <see langword="null"/> if not present.</param>
    /// <param name="ChecksumDownloadUrl">The trusted HTTPS download URL of the matching <c>.sha256</c> checksum asset, or <see langword="null"/> if not present.</param>
    /// <param name="InstallerFileName">The sanitized file name of the Windows installer asset, or <see langword="null"/> if not present.</param>
    public sealed record UpdateInfo(
        string LatestVersion,
        Uri ReleaseUrl,
        Uri? InstallerDownloadUrl = null,
        Uri? ChecksumDownloadUrl = null,
        string? InstallerFileName = null);

    /// <summary>
    /// Checks GitHub Releases for newer versions of ClassPulse, downloads and verifies update installers, and exposes the running application version.
    /// </summary>
    public interface IUpdateCheckService
    {
        /// <summary>
        /// Gets the running application version in <c>Major.Minor.Patch</c> format (with optional prerelease suffix, without build metadata).
        /// </summary>
        string CurrentVersion { get; }

        /// <summary>
        /// Queries the public GitHub Releases API for a newer version than <see cref="CurrentVersion"/>.
        /// Returns <see langword="null"/> when already up to date, when running a <c>0.0.0</c> development build, or if the check fails.
        /// </summary>
        /// <param name="cancellationToken">Cancels the HTTP request.</param>
        /// <returns>Information about the newer release, or <see langword="null"/> if no update is available.</returns>
        Task<UpdateInfo?> CheckForUpdateAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Downloads the Windows installer for <paramref name="update"/> into a temporary folder and verifies its SHA-256 checksum when a checksum asset is available.
        /// Deletes any partial or unverified file on failure.
        /// </summary>
        /// <param name="update">The update metadata containing the installer and optional checksum download URLs.</param>
        /// <param name="progress">Optional progress reporter receiving values in the range <c>0.0</c> to <c>1.0</c>.</param>
        /// <param name="cancellationToken">Cancels the download.</param>
        /// <returns>The local path to the downloaded installer, or <see langword="null"/> if the download or verification failed.</returns>
        Task<string?> DownloadUpdateAsync(UpdateInfo update, IProgress<double>? progress = null, CancellationToken cancellationToken = default);

        /// <summary>
        /// Starts the downloaded Windows installer executable in a separate process.
        /// </summary>
        /// <param name="installerPath">The local path to the verified <c>.exe</c> installer.</param>
        /// <returns><see langword="true"/> if the installer process started; otherwise <see langword="false"/>.</returns>
        bool LaunchInstaller(string installerPath);

        /// <summary>
        /// Opens the given GitHub Release URL in the system default browser.
        /// </summary>
        /// <param name="releaseUrl">The HTTPS GitHub Release URL to open.</param>
        /// <returns><see langword="true"/> if the browser launch succeeded; otherwise <see langword="false"/>.</returns>
        bool OpenReleasePage(Uri releaseUrl);
    }
}
