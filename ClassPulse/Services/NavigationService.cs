using At.luki0606.ClassPulse.ViewModels;
using System;

namespace At.luki0606.ClassPulse.Services
{
    /// <summary>
    /// <see cref="INavigationService"/> implementation that forwards to <see cref="MainWindowViewModel"/>.
    /// </summary>
    public class NavigationService : INavigationService
    {
        private readonly Func<MainWindowViewModel> _getMainWindowViewModel;

        /// <summary>
        /// Initializes a new instance.
        /// </summary>
        /// <param name="getMainWindowViewModel">
        /// Returns the main window's view model. It is called on each navigation and not in the constructor,
        /// because <see cref="MainWindowViewModel"/> depends on view models that depend on this service.
        /// </param>
        public NavigationService(Func<MainWindowViewModel> getMainWindowViewModel)
        {
            _getMainWindowViewModel = getMainWindowViewModel;
        }

        /// <inheritdoc/>
        public void NavigateToHome()
        {
            _getMainWindowViewModel().NavigateToHome();
        }

        /// <inheritdoc/>
        public void NavigateToSettings()
        {
            _getMainWindowViewModel().NavigateToSettings();
        }

        /// <inheritdoc/>
        public void NavigateToClassDetail(ClassDetailViewModel classDetailViewModel)
        {
            _getMainWindowViewModel().NavigateToClassDetail(classDetailViewModel);
        }

        /// <inheritdoc/>
        public void NavigateToStudentDetail(StudentDetailViewModel studentDetailViewModel)
        {
            _getMainWindowViewModel().NavigateToStudentDetail(studentDetailViewModel);
        }
    }
}
