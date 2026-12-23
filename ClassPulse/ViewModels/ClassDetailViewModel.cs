using At.luki0606.ClassPulse.Data.Entities;
using At.luki0606.ClassPulse.Services;
using At.luki0606.ClassPulse.ViewModels.Dialogs;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace At.luki0606.ClassPulse.ViewModels
{
    /// <summary>
    /// View model of the class page, which shows the grade matrix and adds students, assessments and subjects.
    /// </summary>
    public partial class ClassDetailViewModel : ViewModelBase, ILoadablePage
    {
        private readonly IClassService _classService;
        private readonly IDialogService _dialogService;
        private readonly IAssessmentService _assessmentService;
        private readonly INavigationService _navigationService;

        /// <summary>
        /// Gets the class shown on this page.
        /// </summary>
        public SchoolClass SelectedClass { get; }
        /// <summary>
        /// Gets the page title made of the class name and school year.
        /// </summary>
        public string ClassTitle => $"{SelectedClass.Name} / {SelectedClass.SchoolYear}";

        /// <summary>
        /// Gets one matrix row per student.
        /// </summary>
        public ObservableCollection<StudentMatrixRow> StudentRows { get; } = [];
        /// <summary>
        /// Gets the subjects, which form the matrix columns.
        /// </summary>
        public ObservableCollection<SubjectDto> Subjects { get; } = [];

        /// <summary>
        /// Initializes a new instance. It loads nothing: navigating to the page loads it.
        /// </summary>
        /// <param name="selectedClass">The class to show.</param>
        /// <param name="classService">The class service.</param>
        /// <param name="dialogService">The dialog service.</param>
        /// <param name="assessmentService">The assessment service.</param>
        /// <param name="navigationService">The service that changes the page.</param>
        public ClassDetailViewModel(
            SchoolClass selectedClass,
            IClassService classService,
            IDialogService dialogService,
            IAssessmentService assessmentService,
            INavigationService navigationService
            )
        {
            SelectedClass = selectedClass;
            _classService = classService;
            _dialogService = dialogService;
            _assessmentService = assessmentService;
            _navigationService = navigationService;
        }

        /// <inheritdoc/>
        Task ILoadablePage.LoadAsync()
        {
            return LoadDataAsync();
        }

        /// <summary>
        /// Reloads the subjects and students and recalculates all averages. Waits for a load that is already running.
        /// </summary>
        /// <returns>A task that completes when loading has finished.</returns>
        [RelayCommand]
        public Task LoadDataAsync()
        {
            return RunSequentiallyAsync(LoadDataCoreAsync);
        }

        private async Task LoadDataCoreAsync()
        {
            StudentRows.Clear();
            Subjects.Clear();

            List<Subject> allSubjects = await _classService.GetAllSubjectsAsync();
            foreach (Subject sub in allSubjects)
            {
                Subjects.Add(new SubjectDto(sub));
            }

            List<Student> students = await _classService.GetStudentsByClassIdAsync(SelectedClass.Id);

            foreach (Student student in students)
            {
                StudentMatrixRow row = new(student);
                List<Assessment> allStudentAssessments = [];

                foreach (Subject subject in allSubjects)
                {
                    List<Assessment> studentAssessments = [.. student.GetAssessmentsBySubjectId(subject.Id)];
                    allStudentAssessments.AddRange(studentAssessments);
                    double avg = _assessmentService.CalculateSubjectAverage(studentAssessments);
                    string gradeStr = avg > 0 ? avg.ToString("0.0", CultureInfo.CurrentCulture) : "-";
                    int ungradedCount = studentAssessments.Count(a => !a.IsGraded);

                    row.SubjectGradesList.Add(new SubjectGradeDto(subject.Code, gradeStr, ungradedCount));
                }
                double overallAvg = _assessmentService.CalculateSubjectAverage(allStudentAssessments);
                row.OverallAverage = overallAvg > 0 ? overallAvg.ToString("0.0", CultureInfo.CurrentCulture) : "-";
                StudentRows.Add(row);
            }

            OnPropertyChanged(nameof(Subjects));
        }

        [RelayCommand]
        private void BackToHome()
        {
            _navigationService.NavigateToHome();
        }

        [RelayCommand]
        private async Task AddStudentAsync()
        {
            InputDialogResult? result = await _dialogService.ShowInputDialogAsync(
                Resources.Resources.Dialog_NewPupil_Title,
                Resources.Resources.Dialog_NewPupil_Message,
                    new InputField(Resources.Resources.Label_FirstName, Resources.Resources.Dialog_NewPupil_FirstNamePlaceholder),
                    new InputField(Resources.Resources.Label_LastName, Resources.Resources.Dialog_NewPupil_LastNamePlaceholder)
            );

            if (result is { IsConfirmed: true })
            {
                string firstName = result.ViewModel.GetValue(Resources.Resources.Label_FirstName);
                string lastName = result.ViewModel.GetValue(Resources.Resources.Label_LastName);
                if (string.IsNullOrWhiteSpace(firstName) || string.IsNullOrWhiteSpace(lastName))
                {
                    await _dialogService.ShowMessageAsync(
                        Resources.Resources.Dialog_InvalidInput_Title,
                        Resources.Resources.Dialog_RequiredFields_Message);
                    return;
                }

                await RunMutationAsync(async () =>
                {
                    await _classService.AddStudentToSchoolClassAsync(SelectedClass.Id, firstName, lastName);
                    await LoadDataAsync();
                });
            }
        }

        [RelayCommand]
        private async Task AddAssessmentAsync()
        {
            if (Subjects.Count == 0)
            {
                await _dialogService.ShowMessageAsync(
                    Resources.Resources.Dialog_InvalidInput_Title,
                    Resources.Resources.Dialog_SelectSubject_Message);
                return;
            }

            List<string> subjectOptions = [.. Subjects.Select(s => $"{s.ShortName} - {s.Name}")];

            InputField subjectField = new(
                Resources.Resources.Label_Subject,
                Resources.Resources.Dialog_SelectSubject_Message,
                subjectOptions[0],
                subjectOptions
            );

            InputField titleField = new(
                Resources.Resources.Label_Titel,
                $"{Resources.Resources.Label_for_example_abbr} 1. {Resources.Resources.Label_Test}");

            InputField weightField = new(
                Resources.Resources.Label_Weight,
                "1",
                "1"
            );

            InputDialogResult? result = await _dialogService.ShowInputDialogAsync(
                Resources.Resources.Dialog_NewAssessment_Title,
                Resources.Resources.Dialog_NewAssessment_Message,
                subjectField,
                titleField,
                weightField
            );

            if (result is { IsConfirmed: true })
            {
                string selectedOption = result.ViewModel.GetValue(Resources.Resources.Label_Subject);
                string title = result.ViewModel.GetValue(Resources.Resources.Label_Titel);
                string weightStr = result.ViewModel.GetValue(Resources.Resources.Label_Weight);

                int selectedIndex = subjectOptions.IndexOf(selectedOption);
                if (selectedIndex < 0)
                {
                    await _dialogService.ShowMessageAsync(
                        Resources.Resources.Dialog_InvalidInput_Title,
                        Resources.Resources.Dialog_SelectSubject_Message);
                    return;
                }

                SubjectDto selectedSubject = Subjects[selectedIndex];

                if (string.IsNullOrWhiteSpace(title))
                {
                    await _dialogService.ShowMessageAsync(
                        Resources.Resources.Dialog_InvalidInput_Title,
                        Resources.Resources.Dialog_RequiredFields_Message);
                    return;
                }

                // NumberStyles.Float excludes AllowThousands. Otherwise "0.5" under German culture would parse as 5.
                if (!double.TryParse(weightStr, NumberStyles.Float, CultureInfo.CurrentCulture, out double weight)
                    || !Assessment.IsValidWeight(weight))
                {
                    await _dialogService.ShowMessageAsync(
                        Resources.Resources.Dialog_InvalidInput_Title,
                        Resources.Resources.Dialog_InvalidWeight_Message);
                    return;
                }

                await RunMutationAsync(async () =>
                {
                    await _assessmentService.CreateClassAssessmentAsync(
                        schoolClassId: SelectedClass.Id,
                        subjectId: selectedSubject.Id,
                        title: title,
                        weight: weight,
                        assessmentDate: DateTime.Now
                    );

                    await LoadDataAsync();
                });
            }
        }

        [RelayCommand]
        private async Task AddSubjectAsync()
        {
            InputDialogResult? result = await _dialogService.ShowInputDialogAsync(
                Resources.Resources.Dialog_NewSubject_Title,
                Resources.Resources.Dialog_NewSubject_Message,
                new InputField(Resources.Resources.Label_SubjectName, Resources.Resources.Label_Mathematics),
                new InputField(Resources.Resources.Label_ShortName, Resources.Resources.Dialog_NewSubject_ShortNamePlaceholder)
            );
            if (result is { IsConfirmed: true })
            {
                string name = result.ViewModel.GetValue(Resources.Resources.Label_SubjectName);
                string code = result.ViewModel.GetValue(Resources.Resources.Label_ShortName);
                if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(code))
                {
                    await _dialogService.ShowMessageAsync(
                        Resources.Resources.Dialog_InvalidInput_Title,
                        Resources.Resources.Dialog_RequiredFields_Message);
                    return;
                }

                await RunMutationAsync(async () =>
                {
                    await _classService.CreateSubjectAsync(name, code);
                    await LoadDataAsync();
                });
            }
        }

        [RelayCommand]
        private async Task SelectStudentAsync(StudentMatrixRow row)
        {
            StudentDetailViewModel studentDetailVm = new(row.Id, this, _classService, _assessmentService, _dialogService, _navigationService);
            await _navigationService.NavigateToStudentDetailAsync(studentDetailVm);
        }

        [RelayCommand]
        private async Task RemoveStudentAsync(StudentMatrixRow row)
        {
            bool isConfirmed = await _dialogService.ShowConfirmationAsync(
                Resources.Resources.Dialog_RemovePupil_Title,
                string.Format(CultureInfo.CurrentCulture, CompositeFormat.Parse(Resources.Resources.Dialog_RemovePupil_Message), row.FullName),
                Resources.Resources.Label_Delete);
            if (!isConfirmed)
            {
                return;
            }

            await RunMutationAsync(async () =>
            {
                await _classService.RemoveStudentFromClassAsync(SelectedClass.Id, row.Id);
                await LoadDataAsync();
            });
        }

        [RelayCommand]
        private async Task EditStudentNotesAsync(StudentMatrixRow row)
        {
            InputDialogResult? result = await _dialogService.ShowInputDialogAsync(
                title: $"{Resources.Resources.Label_Notes}: {row.FullName}",
                message: Resources.Resources.Label_Notes,
                new InputField(
                    label: Resources.Resources.Label_Notes,
                    placeholder: Resources.Resources.Label_Notes,
                    initialValue: row.GeneralNotes,
                    isMultiline: true
                )
            );

            if (result is { IsConfirmed: true })
            {
                string notes = result.ViewModel.GetValue(Resources.Resources.Label_Notes);
                await RunMutationAsync(async () =>
                {
                    await _classService.UpdateStudentGeneralNotesAsync(row.Id, notes);
                    await LoadDataAsync();
                });
            }
        }

        private async Task RunMutationAsync(Func<Task> action)
        {
            try
            {
                await action();
            }
            catch (Exception ex)
            {
                await _dialogService.ShowMessageAsync(
                    Resources.Resources.Dialog_LoadFailed_Title,
                    $"{Resources.Resources.General_ExceptionHasOccured}\n\n{ex.Message}");
            }
        }
    }

    /// <summary>
    /// Display data of a subject.
    /// </summary>
    public class SubjectDto
    {
        private readonly Subject _subject;

        /// <summary>
        /// Gets the identifier of the subject.
        /// </summary>
        public Guid Id => _subject.Id;
        /// <summary>
        /// Gets the full name of the subject.
        /// </summary>
        public string Name => _subject.Name;
        /// <summary>
        /// Gets the short code of the subject.
        /// </summary>
        public string ShortName => _subject.Code;

        /// <summary>
        /// Initializes a new instance.
        /// </summary>
        /// <param name="subject">The subject to display.</param>
        public SubjectDto(Subject subject)
        {
            _subject = subject;
        }
    }

    /// <summary>
    /// One student's row in the grade matrix.
    /// </summary>
    public class StudentMatrixRow
    {
        private readonly Student _student;

        /// <summary>
        /// Gets the identifier of the student.
        /// </summary>
        public Guid Id => _student.Id;
        /// <summary>
        /// Gets the student's full name.
        /// </summary>
        public string FullName => _student.FullName;
        /// <summary>
        /// Gets the general notes, or an empty string if there are none.
        /// </summary>
        public string GeneralNotes => _student.GeneralNotes ?? string.Empty;
        /// <summary>
        /// Gets or sets the formatted average across all subjects, or <c>-</c> if there are no counted results.
        /// </summary>
        public string OverallAverage { get; set; } = "-";
        /// <summary>
        /// Gets the formatted average per subject, in column order.
        /// </summary>
        public List<SubjectGradeDto> SubjectGradesList { get; } = [];

        /// <summary>
        /// Initializes a new instance.
        /// </summary>
        /// <param name="student">The student to display.</param>
        public StudentMatrixRow(Student student)
        {
            _student = student;
        }
    }

    /// <summary>
    /// One cell of the grade matrix.
    /// </summary>
    public class SubjectGradeDto
    {
        /// <summary>
        /// Gets the short code of the subject.
        /// </summary>
        public string ShortName { get; }
        /// <summary>
        /// Gets the formatted average, or <c>-</c> if there are no counted results.
        /// </summary>
        public string Grade { get; }
        /// <summary>
        /// Gets the number of results in this subject that are not graded yet.
        /// </summary>
        public int UngradedCount { get; }
        /// <summary>
        /// Gets a value indicating whether any result in this subject is not graded yet.
        /// </summary>
        public bool HasUngraded => UngradedCount > 0;
        /// <summary>
        /// Gets the text that shows how many results are not graded yet, in the current language.
        /// </summary>
        public string UngradedText { get; }

        /// <summary>
        /// Initializes a new instance.
        /// </summary>
        /// <param name="shortName">The short code of the subject.</param>
        /// <param name="grade">The formatted average.</param>
        /// <param name="ungradedCount">The number of results that are not graded yet.</param>
        public SubjectGradeDto(string shortName, string grade, int ungradedCount = 0)
        {
            ShortName = shortName;
            Grade = grade;
            UngradedCount = ungradedCount;
            UngradedText = string.Format(CultureInfo.CurrentCulture, CompositeFormat.Parse(Resources.Resources.Label_UngradedCount), ungradedCount);
        }
    }
}
