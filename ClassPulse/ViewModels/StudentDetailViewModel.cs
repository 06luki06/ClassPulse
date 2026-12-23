using At.luki0606.ClassPulse.Data.Entities;
using At.luki0606.ClassPulse.Services;
using At.luki0606.ClassPulse.ViewModels.Dialogs;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Threading.Tasks;

namespace At.luki0606.ClassPulse.ViewModels
{
    /// <summary>
    /// View model of the student page, which shows results per subject and opens the grade editor.
    /// </summary>
    public partial class StudentDetailViewModel : ViewModelBase, ILoadablePage
    {
        private readonly IClassService _classService;
        private readonly IAssessmentService _assessmentService;
        private readonly IDialogService _dialogService;
        private readonly INavigationService _navigationService;
        private readonly ClassDetailViewModel _parentClassDetailVm;

        /// <summary>
        /// Gets the identifier of the student shown on this page.
        /// </summary>
        public Guid StudentId { get; }

        /// <summary>
        /// The loaded student, or <see langword="null"/> if the student was not found or is still loading.
        /// </summary>
        [ObservableProperty]
        private Student? _currentStudent;

        /// <summary>
        /// The student's full name for display.
        /// </summary>
        [ObservableProperty]
        private string _studentName = string.Empty;

        /// <summary>
        /// Gets one group per subject.
        /// </summary>
        public ObservableCollection<SubjectDetailGroup> SubjectGroups { get; } = [];

        /// <summary>
        /// Initializes a new instance. It loads nothing: navigating to the page loads it.
        /// </summary>
        /// <param name="studentId">The identifier of the student.</param>
        /// <param name="parentClassDetailVm">The class page to return to.</param>
        /// <param name="classService">The class service.</param>
        /// <param name="assessmentService">The assessment service.</param>
        /// <param name="dialogService">The dialog service.</param>
        /// <param name="navigationService">The service that changes the page.</param>
        public StudentDetailViewModel(
            Guid studentId,
            ClassDetailViewModel parentClassDetailVm,
            IClassService classService,
            IAssessmentService assessmentService,
            IDialogService dialogService,
            INavigationService navigationService
        )
        {
            StudentId = studentId;
            _parentClassDetailVm = parentClassDetailVm;
            _classService = classService;
            _assessmentService = assessmentService;
            _dialogService = dialogService;
            _navigationService = navigationService;
        }

        /// <inheritdoc/>
        Task ILoadablePage.LoadAsync()
        {
            return LoadStudentDataAsync();
        }

        private Task LoadStudentDataAsync()
        {
            return RunSequentiallyAsync(LoadStudentDataCoreAsync);
        }

        private async Task LoadStudentDataCoreAsync()
        {
            SubjectGroups.Clear();
            CurrentStudent = await _classService.GetStudentDetailsAsync(StudentId);

            if (CurrentStudent == null)
            {
                return;
            }

            StudentName = CurrentStudent.FullName;
            List<Subject> allSubjects = await _classService.GetAllSubjectsAsync();

            foreach (Subject subject in allSubjects)
            {
                List<Assessment> assessments = [.. CurrentStudent.GetAssessmentsBySubjectId(subject.Id)];
                double avg = _assessmentService.CalculateSubjectAverage(assessments);
                bool hasWarning = _assessmentService.HasPerformanceDrop(assessments);

                SubjectGroups.Add(new SubjectDetailGroup(
                    subject.Name,
                    subject.Code,
                    avg > 0 ? avg.ToString("0.0", CultureInfo.CurrentCulture) : "-",
                    hasWarning,
                    assessments
                ));
            }
        }

        [RelayCommand]
        private async Task BackToClassDetailAsync()
        {
            // Navigating loads the class page again, so it shows the grades changed on this page.
            await _navigationService.NavigateToClassDetailAsync(_parentClassDetailVm);
        }

        [RelayCommand]
        private async Task EditAssessmentGradeAsync(Assessment assessment)
        {
            List<Assessment> list = [assessment];
            AssessmentGradeEditViewModel vm = new(assessment.Title, list, _assessmentService, _dialogService);

            bool isConfirmed = await _dialogService.ShowAssessmentGradeEditorAsync(vm);

            if (isConfirmed)
            {
                try
                {
                    await LoadStudentDataAsync();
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



    /// <summary>
    /// A student's results and statistics in one subject.
    /// </summary>
    /// <param name="SubjectName">The full name of the subject.</param>
    /// <param name="SubjectCode">The short code of the subject.</param>
    /// <param name="Average">The formatted average, or <c>-</c> if there are no counted results.</param>
    /// <param name="HasPerformanceDropWarning">Whether a performance drop was detected.</param>
    /// <param name="Assessments">The results in this subject.</param>
    public record SubjectDetailGroup(
        string SubjectName,
        string SubjectCode,
        string Average,
        bool HasPerformanceDropWarning,
        List<Assessment> Assessments
    );
}
