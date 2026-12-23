using At.luki0606.ClassPulse.Services;
using CommunityToolkit.Mvvm.ComponentModel;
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

        /// <summary>
        /// The view model of the page currently shown.
        /// </summary>
        [ObservableProperty]
        private ObservableObject _currentView;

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
        /// <param name="navigationService">The navigation service passed to the settings page.</param>
        /// <param name="dialogService">The service that shows load errors.</param>
        public MainWindowViewModel(
            HomeViewModel homeViewModel,
            ISettingsService settingsService,
            IThemeService themeService,
            INavigationService navigationService,
            IDialogService dialogService)
        {
            HomeVm = homeViewModel;
            _settingsService = settingsService;
            _themeService = themeService;
            _navigationService = navigationService;
            _dialogService = dialogService;

            _currentView = HomeVm;
        }

        /// <summary>
        /// Loads the start page and reports any settings load failure that occurred before the window opened.
        /// </summary>
        /// <returns>A task that completes when the page has loaded and any startup messages have been shown.</returns>
        public async Task InitializeAsync()
        {
            await LoadPageAsync(HomeVm);

            if (_settingsService.ConsumeLoadError() is string loadError)
            {
                await _dialogService.ShowMessageAsync(
                    Resources.Resources.Dialog_SettingsLoadFailed_Title,
                    string.Format(CultureInfo.CurrentCulture, CompositeFormat.Parse(Resources.Resources.Dialog_SettingsLoadFailed_Message), loadError));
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
            CurrentView = new SettingsViewModel(_settingsService, _themeService, _navigationService, _dialogService);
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
