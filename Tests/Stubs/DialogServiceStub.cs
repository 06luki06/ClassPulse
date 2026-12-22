using At.luki0606.ClassPulse.Services;
using At.luki0606.ClassPulse.ViewModels.Dialogs;

namespace At.luki0606.ClassPulse.Tests.Stubs
{
    internal sealed class DialogServiceStub : IDialogService
    {
        public InputDialogResult? NextInputResult { get; set; }

        public List<(string Title, string Message, IReadOnlyList<InputField> Fields)> ShownInputDialogs { get; } = [];

        public List<(string Title, string Message)> ShownMessages { get; } = [];

        public bool NextGradeEditorResult { get; set; }

        public List<AssessmentGradeEditViewModel> ShownGradeEditors { get; } = [];

        public bool NextConfirmationResult { get; set; }

        public List<(string Title, string Message, string ConfirmLabel)> ShownConfirmations { get; } = [];

        public Task<InputDialogResult?> ShowInputDialogAsync(string title, string message, params InputField[] fields)
        {
            ShownInputDialogs.Add((title, message, fields));
            return Task.FromResult(NextInputResult);
        }

        public Task ShowMessageAsync(string title, string message)
        {
            ShownMessages.Add((title, message));
            return Task.CompletedTask;
        }

        public Task<bool> ShowConfirmationAsync(string title, string message, string confirmLabel)
        {
            ShownConfirmations.Add((title, message, confirmLabel));
            return Task.FromResult(NextConfirmationResult);
        }

        public Task<bool> ShowAssessmentGradeEditorAsync(AssessmentGradeEditViewModel viewModel)
        {
            ShownGradeEditors.Add(viewModel);
            return Task.FromResult(NextGradeEditorResult);
        }
    }
}
