using At.luki0606.ClassPulse.ViewModels.Dialogs;
using At.luki0606.ClassPulse.Views.Dialogs;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using System.Threading.Tasks;

namespace At.luki0606.ClassPulse.Services
{
    /// <summary>
    /// <see cref="IDialogService"/> implementation that opens Avalonia windows.
    /// </summary>
    public class AvaloniaDialogService : IDialogService
    {
        /// <inheritdoc/>
        public Task<InputDialogResult?> ShowInputDialogAsync(string title, string message, params InputField[] fields)
        {
            return ShowInputDialogAsync(new InputDialogViewModel(title, message, fields));
        }

        /// <inheritdoc/>
        public async Task<bool> ShowConfirmationAsync(string title, string message, string confirmLabel)
        {
            InputDialogResult? result = await ShowInputDialogAsync(new InputDialogViewModel(title, message, [], confirmLabel));
            return result is { IsConfirmed: true };
        }

        private static async Task<InputDialogResult?> ShowInputDialogAsync(InputDialogViewModel dialogVm)
        {
            InputDialogWindow dialog = new() { DataContext = dialogVm };

            if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop && desktop.MainWindow != null)
            {
                dialogVm.OnCloseRequested += () => dialog.Close();

                await dialog.ShowDialog<bool>(desktop.MainWindow);
                return new InputDialogResult(dialogVm.IsConfirmed, dialogVm);
            }

            return null;
        }

        /// <inheritdoc/>
        public async Task ShowMessageAsync(string title, string message)
        {
            if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop && desktop.MainWindow != null)
            {
                MessageDialogViewModel dialogVm = new(title, message);
                MessageDialogWindow dialog = new() { DataContext = dialogVm };
                dialogVm.OnCloseRequested += () => dialog.Close();

                await dialog.ShowDialog(desktop.MainWindow);
            }
        }

        /// <inheritdoc/>
        public async Task<bool> ShowAssessmentGradeEditorAsync(AssessmentGradeEditViewModel viewModel)
        {
            if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop && desktop.MainWindow != null)
            {
                AssessmentGradeEditWindow dialog = new() { DataContext = viewModel };
                viewModel.OnCloseRequested += () => dialog.Close();

                await dialog.ShowDialog(desktop.MainWindow);
                return viewModel.IsConfirmed;
            }

            return false;
        }
    }
}
