using At.luki0606.ClassPulse.Data.Entities;
using At.luki0606.ClassPulse.Services;

namespace At.luki0606.ClassPulse.Tests.Stubs
{
    internal sealed class AssessmentServiceStub : IAssessmentService
    {
        private readonly List<Assessment> _assessments = [];
        private readonly List<SubjectNote> _subjectNotes = [];

        private readonly Dictionary<Guid, Guid> _studentToClassMap = [];

        public void RegisterStudentToClass(Guid studentId, Guid schoolClassId)
        {
            _studentToClassMap[studentId] = schoolClassId;
        }

        public Task<SubjectNote> AddSubjectNoteAsync(Guid studentId, Guid subjectId, string noteText)
        {
            SubjectNote subjectNote = new(noteText, studentId, subjectId, DateTime.Now);
            _subjectNotes.Add(subjectNote);
            return Task.FromResult(subjectNote);
        }

        public double CalculateSubjectAverage(IEnumerable<Assessment> assessments)
        {
            List<Assessment> list = assessments
                .Where(a => a.CountsInStatistics)
                .ToList();

            if (list.Count == 0)
            {
                return 0.0;
            }

            double totalWeightedGrades = list.Sum(a => a.Grade * a.Weight);
            double totalWeight = list.Sum(a => a.Weight);

            return totalWeight > 0 ? Math.Round(totalWeightedGrades / totalWeight, 2) : 0.0;
        }

        public Task<List<Assessment>> CreateClassAssessmentAsync(
            Guid schoolClassId,
            Guid subjectId,
            string title,
            DateTime assessmentDate,
            double weight = 1)
        {
            List<Guid> studentIds = [.. _studentToClassMap
                .Where(kvp => kvp.Value == schoolClassId)
                .Select(kvp => kvp.Key)];

            if (studentIds.Count == 0)
            {
                throw new InvalidOperationException("No students found in the specified class.");
            }

            List<Assessment> newAssessments = [];

            foreach (Guid studentId in studentIds)
            {
                Assessment assessment = Assessment.CreateUngraded(
                    title: title,
                    date: assessmentDate,
                    studentId: studentId,
                    subjectId: subjectId,
                    weight: weight
                );
                newAssessments.Add(assessment);
            }

            _assessments.AddRange(newAssessments);
            return Task.FromResult(newAssessments);
        }

        public bool HasPerformanceDrop(IEnumerable<Assessment> assessments)
        {
            List<Assessment> sorted = [.. assessments
                .Where(a => a.CountsInStatistics)
                .OrderByDescending(a => a.Date)];

            if (sorted.Count < 3)
            {
                return false;
            }

            double recentAvg = sorted.Take(2).Average(a => a.Grade);
            double overallAvg = sorted.Average(a => a.Grade);

            return (recentAvg - overallAvg) >= 0.75;
        }

        public Task UpdateAssessmentFeedbackAsync(Guid assessmentId, string? positiveFeedback, string? improvementNotes)
        {
            Assessment assessment = _assessments.FirstOrDefault(a => a.Id == assessmentId)
                ?? throw new InvalidOperationException("Assessment not found.");

            assessment.UpdateFeedback(positiveFeedback, improvementNotes);
            return Task.CompletedTask;
        }

        public Task UpdateAssessmentGradeAsync(
            Guid assessmentId,
            double grade,
            string? positiveFeedback = null,
            string? improvementNotes = null,
            bool hasParticipated = true)
        {
            Assessment assessment = _assessments.FirstOrDefault(a => a.Id == assessmentId)
                ?? throw new InvalidOperationException("Assessment not found.");

            assessment.Update(
                title: assessment.Title,
                date: assessment.Date,
                grade: grade,
                weight: assessment.Weight,
                positiveFeedback: positiveFeedback,
                improvementNotes: improvementNotes,
                hasParticipated: hasParticipated
            );

            return Task.CompletedTask;
        }

        public Task<List<Assessment>> GetAssessmentsByTitleAndSubjectAsync(Guid schoolClassId, Guid subjectId, string title)
        {
            string trimmedTitle = title.Trim();
            List<Guid> studentIdsInClass = [.. _studentToClassMap
                .Where(kvp => kvp.Value == schoolClassId)
                .Select(kvp => kvp.Key)];

            List<Assessment> matchingAssessments = [.. _assessments
                .Where(a => a.SubjectId == subjectId &&
                            a.Title.Trim() == trimmedTitle &&
                            studentIdsInClass.Contains(a.StudentId))];

            return Task.FromResult(matchingAssessments);
        }
    }
}
