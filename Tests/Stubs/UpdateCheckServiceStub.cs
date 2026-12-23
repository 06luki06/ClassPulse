using At.luki0606.ClassPulse.Services;

namespace At.luki0606.ClassPulse.Tests.Stubs
{
    internal sealed class UpdateCheckServiceStub : IUpdateCheckService
    {
        public string CurrentVersion { get; set; } = "1.0.0";
        public UpdateInfo? NextUpdate { get; set; }
        public Exception? CheckException { get; set; }
        public int CheckCallCount { get; private set; }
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

        public bool OpenReleasePage(Uri releaseUrl)
        {
            OpenedReleaseUrls.Add(releaseUrl);
            return true;
        }
    }
}
