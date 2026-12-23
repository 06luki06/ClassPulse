using At.luki0606.ClassPulse.Data;
using At.luki0606.ClassPulse.Data.Entities;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace At.luki0606.ClassPulse.Services
{
    /// <summary>
    /// Default <see cref="IAssessmentService"/> implementation. Each operation uses its own <see cref="AppDbContext"/>, so returned entities are not tracked.
    /// </summary>
    public class AssessmentService : IAssessmentService
    {
        private readonly IDbContextFactory<AppDbContext> _dbContextFactory;
        private readonly TimeProvider _timeProvider;

        /// <summary>
        /// Initializes a new instance.
        /// </summary>
        /// <param name="dbContextFactory">Creates a short-lived database context for each operation.</param>
        /// <param name="timeProvider">Provides the current time when creating notes. Defaults to <see cref="TimeProvider.System"/> if omitted.</param>
        public AssessmentService(IDbContextFactory<AppDbContext> dbContextFactory, TimeProvider? timeProvider = null)
        {
            _dbContextFactory = dbContextFactory;
            _timeProvider = timeProvider ?? TimeProvider.System;
        }

        /// <inheritdoc/>
        public async Task<SubjectNote> AddSubjectNoteAsync(Guid studentId, Guid subjectId, string noteText)
        {
            await using AppDbContext dbContext = await _dbContextFactory.CreateDbContextAsync();
            SubjectNote subjectNote = new(noteText, studentId, subjectId, _timeProvider.GetLocalNow().DateTime);
            dbContext.SubjectNotes.Add(subjectNote);
            await dbContext.SaveChangesAsync();
            return subjectNote;
        }

        /// <inheritdoc/>
        public double CalculateSubjectAverage(IEnumerable<Assessment> assessments)
        {
            List<Assessment> list = assessments
                .Where(a => a.CountsInStatistics)
                .ToList();

            if (list.Count == 0)
            {
                return 0.0;
            }

            double totalWeight = list.Sum(a => a.Weight);
            if (totalWeight <= 0)
            {
                return 0.0;
            }

            double totalWeightedGrades = list.Sum(a => a.Grade * a.Weight);
            return Math.Round(totalWeightedGrades / totalWeight, 2);
        }

        /// <inheritdoc/>
        public async Task<List<Assessment>> CreateClassAssessmentAsync(Guid schoolClassId, Guid subjectId, string title, DateTime assessmentDate, double weight = 1)
        {
            await using AppDbContext dbContext = await _dbContextFactory.CreateDbContextAsync();
            List<Guid> studentIds = await dbContext.Students
                .Where(s => s.SchoolClassId == schoolClassId)
                .Select(s => s.Id)
                .ToListAsync();

            if (studentIds.Count == 0)
            {
                throw new InvalidOperationException("No students found in the specified class.");
            }

            List<Assessment> newAssessments = [.. studentIds
                .Select(studentId => Assessment.CreateUngraded(
                    title: title,
                    date: assessmentDate,
                    studentId: studentId,
                    subjectId: subjectId,
                    weight: weight
                ))];

            await dbContext.Assessments.AddRangeAsync(newAssessments);
            await dbContext.SaveChangesAsync();

            return newAssessments;
        }

        /// <inheritdoc/>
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

        /// <inheritdoc/>
        public async Task UpdateAssessmentGradeAsync(Guid assessmentId, double grade, string? positiveFeedback = null, string? improvementNotes = null, bool hasParticipated = true)
        {
            await using AppDbContext dbContext = await _dbContextFactory.CreateDbContextAsync();
            Assessment assessment = await dbContext.Assessments.FindAsync(assessmentId)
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
            await dbContext.SaveChangesAsync();
        }

        /// <inheritdoc/>
        public async Task UpdateAssessmentFeedbackAsync(Guid assessmentId, string? positiveFeedback, string? improvementNotes)
        {
            await using AppDbContext dbContext = await _dbContextFactory.CreateDbContextAsync();
            Assessment assessment = await dbContext.Assessments.FindAsync(assessmentId)
                ?? throw new InvalidOperationException("Assessment not found.");

            assessment.UpdateFeedback(positiveFeedback, improvementNotes);
            await dbContext.SaveChangesAsync();
        }

        /// <inheritdoc/>
        public async Task<List<Assessment>> GetAssessmentsByTitleAndSubjectAsync(Guid schoolClassId, Guid subjectId, string title)
        {
            string trimmedTitle = title.Trim();
            await using AppDbContext dbContext = await _dbContextFactory.CreateDbContextAsync();
            return await dbContext.Assessments
                .AsNoTracking()
                .Where(a => a.SubjectId == subjectId &&
                            a.Title.Trim() == trimmedTitle &&
                            a.Student != null &&
                            a.Student.SchoolClassId == schoolClassId)
                .OrderBy(a => a.Student!.LastName)
                .ThenBy(a => a.Student!.FirstName)
                .ToListAsync();
        }
    }
}
