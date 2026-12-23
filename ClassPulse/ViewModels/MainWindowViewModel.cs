using At.luki0606.ClassPulse.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Globalization;
using System.Text;
using System.Threading.Tasks;

namespace At.luki0606.ClassPulse.ViewModels
{
    /// <summary>
    /// Holds the current page, performs navigation between pages and loads each page when it is shown.
    /// </summary>
    public partial class MainWindowViewModel : ViewModelBase
    {
        private readonly ISettingsService _settingsService;
        private readonly IThemeService _themeService;
        private readonly INavigationService _navigationService;
        private readonly IDialogService _dialogService;
        private readonly IUpdateCheckService _updateCheckService;

        /// <summary>
        /// The view model of the page currently shown.
        /// </summary>
        [ObservableProperty]
        private ObservableObject _currentView;

        /// <summary>
        /// Raised when the application should shut down after launching a downloaded update installer.
        /// </summary>
        public event Action? ShutdownRequested;

        /// <summary>
        /// The available update found on startup, or <see langword="null"/> if none is shown.
        /// </summary>
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(HasAvailableUpdate))]
        [NotifyPropertyChangedFor(nameof(UpdateAvailableMessage))]
        [NotifyPropertyChangedFor(nameof(UpdateBannerText))]
        [NotifyPropertyChangedFor(nameof(CanInstallUpdate))]
        private UpdateInfo? _availableUpdate;

        /// <summary>
        /// Whether an update installer is currently being downloaded.
        /// </summary>
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(CanInstallUpdate))]
        [NotifyPropertyChangedFor(nameof(CanDismissUpdate))]
        [NotifyPropertyChangedFor(nameof(UpdateBannerText))]
        private bool _isDownloadingUpdate;

        /// <summary>
        /// The current update download progress percentage from 0 to 100.
        /// </summary>
        [ObservableProperty]
        private double _updateDownloadProgress;

        /// <summary>
        /// Whether the last update download or installer launch attempt failed.
        /// </summary>
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(CanInstallUpdate))]
        [NotifyPropertyChangedFor(nameof(UpdateBannerText))]
        private bool _updateDownloadFailed;

        /// <summary>
        /// Gets a value indicating whether an update notification banner should be shown.
        /// </summary>
        public bool HasAvailableUpdate => AvailableUpdate is not null;

        /// <summary>
        /// Gets a value indicating whether the install update button is visible and enabled.
        /// </summary>
        public bool CanInstallUpdate => AvailableUpdate is not null && !IsDownloadingUpdate && !UpdateDownloadFailed;

        /// <summary>
        /// Gets a value indicating whether the update banner can be dismissed.
        /// </summary>
        public bool CanDismissUpdate => !IsDownloadingUpdate;

        /// <summary>
        /// Gets the localized update notification message for <see cref="AvailableUpdate"/>.
        /// </summary>
        public string UpdateAvailableMessage => AvailableUpdate is null
            ? string.Empty
            : string.Format(CultureInfo.CurrentCulture, CompositeFormat.Parse(Resources.Resources.UpdateBanner_Message), AvailableUpdate.LatestVersion);

        /// <summary>
        /// Gets the localized text currently shown in the update banner based on download state.
        /// </summary>
        public string UpdateBannerText
        {
            get
            {
                if (IsDownloadingUpdate)
                {
                    return Resources.Resources.UpdateBanner_Downloading;
                }

                if (UpdateDownloadFailed)
                {
                    return Resources.Resources.UpdateBanner_DownloadFailed;
                }

                return UpdateAvailableMessage;
            }
        }

        /// <summary>
        /// Gets the view model of the start page, which is kept for the whole application lifetime.
        /// </summary>
        public HomeViewModel HomeVm { get; }

        /// <summary>
        /// Initializes a new instance that shows the home page. The page is loaded by <see cref="InitializeAsync"/>.
        /// </summary>
        /// <param name="homeViewModel">The view model of the start page.</param>
        /// <param name="settingsService">The service passed to the settings page.</param>
        /// <param name="themeService">The theme service passed to the settings page.</param>
        /// <param name="navigationService">The service passed to the settings page.</param>
        /// <param name="dialogService">The service that shows load errors.</param>
        /// <param name="updateCheckService">The service that checks for newer releases on startup.</param>
        public MainWindowViewModel(
            HomeViewModel homeViewModel,
            ISettingsService settingsService,
            IThemeService themeService,
            INavigationService navigationService,
            IDialogService dialogService,
            IUpdateCheckService updateCheckService)
        {
            HomeVm = homeViewModel;
            _settingsService = settingsService;
            _themeService = themeService;
            _navigationService = navigationService;
            _dialogService = dialogService;
            _updateCheckService = updateCheckService;

            _currentView = HomeVm;
        }

        /// <summary>
        /// Loads the start page, reports any settings load failure that occurred before the window opened,
        /// and checks for a newer GitHub release when enabled in settings.
        /// </summary>
        /// <returns>A task that completes when the page has loaded and any startup checks have finished.</returns>
        public async Task InitializeAsync()
        {
            await LoadPageAsync(HomeVm);

            string? loadError = _settingsService.ConsumeLoadError();
            if (loadError is not null)
            {
                await _dialogService.ShowMessageAsync(
                    Resources.Resources.Dialog_SettingsLoadFailed_Title,
                    string.Format(CultureInfo.CurrentCulture, CompositeFormat.Parse(Resources.Resources.Dialog_SettingsLoadFailed_Message), loadError));
            }

            bool shouldCheckForUpdates = loadError is not null;
            if (!shouldCheckForUpdates)
            {
                shouldCheckForUpdates = _settingsService.LoadSettings().CheckForUpdatesOnStartup;
                _ = _settingsService.ConsumeLoadError();
            }

            if (shouldCheckForUpdates)
            {
                await CheckForUpdateSafelyAsync();
            }
        }

        [RelayCommand]
        private async Task InstallUpdateAsync()
        {
            if (AvailableUpdate is null || IsDownloadingUpdate)
            {
                return;
            }

            if (AvailableUpdate.InstallerDownloadUrl is null)
            {
                _updateCheckService.OpenReleasePage(AvailableUpdate.ReleaseUrl);
                return;
            }

            IsDownloadingUpdate = true;
            UpdateDownloadFailed = false;
            UpdateDownloadProgress = 0;

            try
            {
                Progress<double> progress = new(fraction => UpdateDownloadProgress = Math.Clamp(fraction * 100.0, 0.0, 100.0));
                string? installerPath = await _updateCheckService.DownloadUpdateAsync(AvailableUpdate, progress);
                if (installerPath is not null && _updateCheckService.LaunchInstaller(installerPath))
                {
                    ShutdownRequested?.Invoke();
                    return;
                }

                UpdateDownloadFailed = true;
            }
            catch (Exception)
            {
                UpdateDownloadFailed = true;
            }
            finally
            {
                IsDownloadingUpdate = false;
            }
        }

        [RelayCommand]
        private void OpenUpdateRelease()
        {
            if (AvailableUpdate is not null)
            {
                _updateCheckService.OpenReleasePage(AvailableUpdate.ReleaseUrl);
            }
        }

        [RelayCommand]
        private void DismissUpdateNotification()
        {
            if (!IsDownloadingUpdate)
            {
                UpdateDownloadFailed = false;
                AvailableUpdate = null;
            }
        }

        private async Task CheckForUpdateSafelyAsync()
        {
            try
            {
                AvailableUpdate = await _updateCheckService.CheckForUpdateAsync();
            }
            catch (Exception)
            {
                // Fail silently so startup is never disrupted by update checks.
            }
        }

        /// <summary>
        /// Shows the start page without loading it again, so the selected class stays selected.
        /// </summary>
        public void NavigateToHome()
        {
            CurrentView = HomeVm;
        }

        /// <summary>
        /// Shows a class page and loads its data.
        /// </summary>
        /// <param name="classDetailViewModel">The view model of the class page.</param>
        /// <returns>A task that completes when the page has loaded or its error has been shown.</returns>
        public Task NavigateToClassDetailAsync(ClassDetailViewModel classDetailViewModel)
        {
            CurrentView = classDetailViewModel;
            return LoadPageAsync(classDetailViewModel);
        }

        /// <summary>
        /// Shows a new settings page.
        /// </summary>
        public void NavigateToSettings()
        {
            CurrentView = new SettingsViewModel(_settingsService, _themeService, _navigationService, _dialogService, _updateCheckService);
        }

        /// <summary>
        /// Shows a student page and loads its data.
        /// </summary>
        /// <param name="studentDetailViewModel">The view model of the student page.</param>
        /// <returns>A task that completes when the page has loaded or its error has been shown.</returns>
        public Task NavigateToStudentDetailAsync(StudentDetailViewModel studentDetailViewModel)
        {
            CurrentView = studentDetailViewModel;
            return LoadPageAsync(studentDetailViewModel);
        }

        // The one place that handles errors of page loads: the user sees a message, and the app keeps running.
        private async Task LoadPageAsync(ILoadablePage page)
        {
            try
            {
                await page.LoadAsync();
            }
            catch (Exception ex)
            {
                await _dialogService.ShowMessageAsync(
                    Resources.Resources.Dialog_LoadFailed_Title,
                    $"{Resources.Resources.Dialog_LoadFailed_Message}\n\n{ex.Message}");
            }
        }
    }
}
