using At.luki0606.ClassPulse.ViewModels.Dialogs;
using System.Threading.Tasks;

namespace At.luki0606.ClassPulse.Services
{
    /// <summary>
    /// Shows dialogs from view models without a dependency on view types.
    /// </summary>
    public interface IDialogService
    {
        /// <summary>
        /// Shows a modal input dialog and waits until it closes.
        /// </summary>
        /// <param name="title">The window title.</param>
        /// <param name="message">The message above the fields.</param>
        /// <param name="fields">The input fields to show.</param>
        /// <returns>The result, or <see langword="null"/> if no main window is available.</returns>
        Task<InputDialogResult?> ShowInputDialogAsync(string title, string message, params InputField[] fields);

        /// <summary>
        /// Shows a modal message, for example about invalid input, and waits until it closes. Does nothing if no main window is available.
        /// </summary>
        /// <param name="title">The window title.</param>
        /// <param name="message">The message to show.</param>
        /// <returns>A task that completes when the message has closed.</returns>
        Task ShowMessageAsync(string title, string message);

        /// <summary>
        /// Asks the user to confirm an action, for example a delete, and waits until the dialog closes.
        /// </summary>
        /// <param name="title">The window title.</param>
        /// <param name="message">The question, which should name what the action affects.</param>
        /// <param name="confirmLabel">The label of the button that confirms, such as the delete label.</param>
        /// <returns><see langword="true"/> if the user confirmed; otherwise, including when no main window is available, <see langword="false"/>.</returns>
        Task<bool> ShowConfirmationAsync(string title, string message, string confirmLabel);

        /// <summary>
        /// Shows the modal grade editor and waits until it closes. Does nothing if no main window is available.
        /// </summary>
        /// <param name="viewModel">The editor's view model, which saves the entered values.</param>
        /// <returns><see langword="true"/> if the user saved the entries; otherwise <see langword="false"/>.</returns>
        Task<bool> ShowAssessmentGradeEditorAsync(AssessmentGradeEditViewModel viewModel);
    }

    /// <summary>
    /// The outcome of an input dialog.
    /// </summary>
    /// <param name="IsConfirmed">Whether the user confirmed the dialog.</param>
    /// <param name="ViewModel">The dialog's view model, which holds the entered values.</param>
    public record InputDialogResult(bool IsConfirmed, InputDialogViewModel ViewModel);
}
