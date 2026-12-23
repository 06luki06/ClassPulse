using At.luki0606.ClassPulse.ViewModels.Dialogs;
using At.luki0606.ClassPulse.Views.Dialogs;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using System;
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
            if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop && desktop.MainWindow != null)
            {
                InputDialogWindow dialog = new() { DataContext = dialogVm };
                Action closeHandler = dialog.Close;
                dialogVm.OnCloseRequested += closeHandler;
                try
                {
                    await dialog.ShowDialog(desktop.MainWindow);
                    return new InputDialogResult(dialogVm.IsConfirmed, dialogVm);
                }
                finally
                {
                    dialogVm.OnCloseRequested -= closeHandler;
                }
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
                Action closeHandler = dialog.Close;
                dialogVm.OnCloseRequested += closeHandler;
                try
                {
                    await dialog.ShowDialog(desktop.MainWindow);
                }
                finally
                {
                    dialogVm.OnCloseRequested -= closeHandler;
                }
            }
        }

        /// <inheritdoc/>
        public async Task<bool> ShowAssessmentGradeEditorAsync(AssessmentGradeEditViewModel viewModel)
        {
            if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop && desktop.MainWindow != null)
            {
                AssessmentGradeEditWindow dialog = new() { DataContext = viewModel };
                Action closeHandler = dialog.Close;
                viewModel.OnCloseRequested += closeHandler;
                try
                {
                    await dialog.ShowDialog(desktop.MainWindow);
                    return viewModel.IsConfirmed;
                }
                finally
                {
                    viewModel.OnCloseRequested -= closeHandler;
                }
            }

            return false;
        }
    }
}
