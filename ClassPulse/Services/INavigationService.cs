using At.luki0606.ClassPulse.ViewModels;
using System.Threading.Tasks;

namespace At.luki0606.ClassPulse.Services
{
    /// <summary>
    /// Changes the page shown in the main window, so that view models do not depend on the application or the service provider.
    /// </summary>
    public interface INavigationService
    {
        /// <summary>
        /// Shows the start page without loading it again, so the selected class stays selected.
        /// </summary>
        void NavigateToHome();

        /// <summary>
        /// Shows a new settings page.
        /// </summary>
        void NavigateToSettings();

        /// <summary>
        /// Shows a class page and loads its data. A load error is shown to the user and not thrown.
        /// </summary>
        /// <param name="classDetailViewModel">The view model of the class page.</param>
        /// <returns>A task that completes when the page has loaded or its error has been shown.</returns>
        Task NavigateToClassDetailAsync(ClassDetailViewModel classDetailViewModel);

        /// <summary>
        /// Shows a student page and loads its data. A load error is shown to the user and not thrown.
        /// </summary>
        /// <param name="studentDetailViewModel">The view model of the student page.</param>
        /// <returns>A task that completes when the page has loaded or its error has been shown.</returns>
        Task NavigateToStudentDetailAsync(StudentDetailViewModel studentDetailViewModel);
    }
}
