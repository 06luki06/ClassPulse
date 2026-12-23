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
    public sealed record UpdateInfo(string LatestVersion, Uri ReleaseUrl);

    /// <summary>
    /// Checks GitHub Releases for newer versions of ClassPulse and exposes the running application version.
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
        /// Opens the given GitHub Release URL in the system default browser.
        /// </summary>
        /// <param name="releaseUrl">The HTTPS GitHub Release URL to open.</param>
        /// <returns><see langword="true"/> if the browser launch succeeded; otherwise <see langword="false"/>.</returns>
        bool OpenReleasePage(Uri releaseUrl);
    }
}
