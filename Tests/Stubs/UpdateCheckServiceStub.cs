using At.luki0606.ClassPulse.Services;

namespace At.luki0606.ClassPulse.Tests.Stubs
{
    internal sealed class UpdateCheckServiceStub : IUpdateCheckService
    {
        public string CurrentVersion { get; set; } = "1.0.0";
        public UpdateInfo? NextUpdate { get; set; }
        public Exception? CheckException { get; set; }
        public string? NextDownloadPath { get; set; }
        public Exception? DownloadException { get; set; }
        public bool LaunchInstallerResult { get; set; } = true;
        public int CheckCallCount { get; private set; }
        public List<UpdateInfo> DownloadedUpdates { get; } = [];
        public List<string> LaunchedInstallers { get; } = [];
        public List<Uri> OpenedReleaseUrls { get; } = [];

        public Task<UpdateInfo?> CheckForUpdateAsync(CancellationToken cancellationToken = default)
        {
            CheckCallCount++;

            if (CheckException is not null)
            {
                return Task.FromException<UpdateInfo?>(CheckException);
            }

            return Task.FromResult(NextUpdate);
        }

        public Task<string?> DownloadUpdateAsync(UpdateInfo update, IProgress<double>? progress = null, CancellationToken cancellationToken = default)
        {
            DownloadedUpdates.Add(update);

            if (DownloadException is not null)
            {
                return Task.FromException<string?>(DownloadException);
            }

            progress?.Report(1.0);
            return Task.FromResult(NextDownloadPath);
        }

        public bool LaunchInstaller(string installerPath)
        {
            LaunchedInstallers.Add(installerPath);
            return LaunchInstallerResult;
        }

        public bool OpenReleasePage(Uri releaseUrl)
        {
            OpenedReleaseUrls.Add(releaseUrl);
            return true;
        }
    }
}
