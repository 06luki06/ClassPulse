using At.luki0606.ClassPulse.Data.Entities;
using At.luki0606.ClassPulse.Services;
using At.luki0606.ClassPulse.ViewModels.Dialogs;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;
using System.Threading.Tasks;

namespace At.luki0606.ClassPulse.ViewModels
{
    /// <summary>
    /// View model of the start page, which lists, creates and deletes classes.
    /// </summary>
    public partial class HomeViewModel : ViewModelBase, ILoadablePage
    {
        private readonly IClassService _classService;
        private readonly IDialogService _dialogService;
        private readonly IAssessmentService _assessmentService;
        private readonly INavigationService _navigationService;

        private bool HasSelectedClass => SelectedClass != null;

        /// <summary>
        /// The class currently selected in the list.
        /// </summary>
        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(GoToClassCommand))]
        [NotifyCanExecuteChangedFor(nameof(DeleteClassCommand))]
        private SchoolClass? _selectedClass;

        /// <summary>
        /// Gets the classes shown in the list.
        /// </summary>
        public ObservableCollection<SchoolClass> SchoolClasses { get; } = [];

        /// <summary>
        /// Initializes a new instance. It loads nothing: <see cref="MainWindowViewModel.InitializeAsync"/> loads the classes.
        /// </summary>
        /// <param name="classService">The class service.</param>
        /// <param name="dialogService">The dialog service.</param>
        /// <param name="assessmentService">The assessment service passed to class pages.</param>
        /// <param name="navigationService">The service that changes the page.</param>
        public HomeViewModel(IClassService classService, IDialogService dialogService, IAssessmentService assessmentService, INavigationService navigationService)
        {
            _classService = classService;
            _dialogService = dialogService;
            _assessmentService = assessmentService;
            _navigationService = navigationService;
        }

        /// <inheritdoc/>
        Task ILoadablePage.LoadAsync()
        {
            return LoadClassesAsync();
        }

        /// <summary>
        /// Reloads the classes and selects the first one, if any. Waits for a load that is already running.
        /// </summary>
        /// <returns>A task that completes when loading has finished.</returns>
        [RelayCommand]
        public Task LoadClassesAsync()
        {
            return RunSequentiallyAsync(LoadClassesCoreAsync);
        }

        private async Task LoadClassesCoreAsync()
        {
            SchoolClasses.Clear();
            List<SchoolClass> classes = await _classService.GetAllClassesAsync();
            foreach (SchoolClass schoolClass in classes)
            {
                SchoolClasses.Add(schoolClass);
            }

            SelectedClass = SchoolClasses.Count > 0 ? SchoolClasses[0] : null;
        }

        /// <summary>
        /// Asks for a name and school year and creates a class if the user confirms with valid values.
        /// </summary>
        /// <returns>A task that completes when the dialog is closed and the class is saved.</returns>
        [RelayCommand]
        public async Task CreateClassAsync()
        {
            int currentYear = DateTime.Now.Year;

            InputDialogResult? result = await _dialogService.ShowInputDialogAsync(
                title: Resources.Resources.Dialog_NewClass_Title,
                message: Resources.Resources.Dialog_NewClass_Message,
                new InputField(Resources.Resources.Label_ClassName, $"{Resources.Resources.Label_for_example_abbr} 1a"),
                new InputField(Resources.Resources.Label_SchoolYear, $"{Resources.Resources.Label_for_example_abbr} {currentYear}/{currentYear + 1}", $"{currentYear}/{currentYear + 1}")
            );

            if (result is { IsConfirmed: true })
            {
                string name = result.ViewModel.GetValue(Resources.Resources.Label_ClassName);
                string schoolYear = result.ViewModel.GetValue(Resources.Resources.Label_SchoolYear);

                if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(schoolYear))
                {
                    await _dialogService.ShowMessageAsync(
                        Resources.Resources.Dialog_InvalidInput_Title,
                        Resources.Resources.Dialog_RequiredFields_Message);
                    return;
                }

                if (!SchoolClass.IsValidSchoolYear(schoolYear))
                {
                    await _dialogService.ShowMessageAsync(
                        Resources.Resources.Dialog_InvalidInput_Title,
                        Resources.Resources.Dialog_InvalidSchoolYear_Message);
                    return;
                }

                try
                {
                    SchoolClass newClass = await _classService.CreateClassAsync(name, schoolYear);
                    SchoolClasses.Add(newClass);
                    SelectedClass = newClass;
                }
                catch (Exception ex)
                {
                    await _dialogService.ShowMessageAsync(
                        Resources.Resources.Dialog_LoadFailed_Title,
                        $"{Resources.Resources.General_ExceptionHasOccured}\n\n{ex.Message}");
                }
            }
        }

        [RelayCommand(CanExecute = nameof(HasSelectedClass))]
        private async Task DeleteClassAsync()
        {
            SchoolClass? classToDelete = SelectedClass;
            if (classToDelete == null)
            {
                return;
            }

            bool isConfirmed = await _dialogService.ShowConfirmationAsync(
                Resources.Resources.Dialog_DeleteClass_Title,
                string.Format(CultureInfo.CurrentCulture, CompositeFormat.Parse(Resources.Resources.Dialog_DeleteClass_Message), $"{classToDelete.Name} ({classToDelete.SchoolYear})"),
                Resources.Resources.Label_Delete);
            if (!isConfirmed)
            {
                return;
            }

            try
            {
                await _classService.DeleteClassAsync(classToDelete.Id);
                SchoolClasses.Remove(classToDelete);

                if (SelectedClass == classToDelete || SelectedClass == null)
                {
                    SelectedClass = SchoolClasses.Count > 0 ? SchoolClasses[0] : null;
                }
            }
            catch (Exception ex)
            {
                await _dialogService.ShowMessageAsync(
                    Resources.Resources.Dialog_LoadFailed_Title,
                    $"{Resources.Resources.General_ExceptionHasOccured}\n\n{ex.Message}");
            }
        }

        [RelayCommand(CanExecute = nameof(HasSelectedClass))]
        private async Task GoToClassAsync()
        {
            if (SelectedClass == null)
            {
                return;
            }

            ClassDetailViewModel classDetailVm = new(SelectedClass, _classService, _dialogService, _assessmentService, _navigationService);
            await _navigationService.NavigateToClassDetailAsync(classDetailVm);
        }

        [RelayCommand]
        private void GoToSettings()
        {
            _navigationService.NavigateToSettings();
        }
    }
}
