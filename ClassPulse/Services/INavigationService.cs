using At.luki0606.ClassPulse.ViewModels;

namespace At.luki0606.ClassPulse.Services
{
    /// <summary>
    /// Changes the page shown in the main window, so that view models do not depend on the application or the service provider.
    /// </summary>
    public interface INavigationService
    {
        /// <summary>
        /// Shows the start page.
        /// </summary>
        void NavigateToHome();

        /// <summary>
        /// Shows a new settings page.
        /// </summary>
        void NavigateToSettings();

        /// <summary>
        /// Shows a class page.
        /// </summary>
        /// <param name="classDetailViewModel">The view model of the class page.</param>
        void NavigateToClassDetail(ClassDetailViewModel classDetailViewModel);

        /// <summary>
        /// Shows a student page.
        /// </summary>
        /// <param name="studentDetailViewModel">The view model of the student page.</param>
        void NavigateToStudentDetail(StudentDetailViewModel studentDetailViewModel);
    }
}
