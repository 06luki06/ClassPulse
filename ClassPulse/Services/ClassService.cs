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
    /// Default <see cref="IClassService"/> implementation. Each operation uses its own <see cref="AppDbContext"/>, so returned entities are not tracked.
    /// </summary>
    public class ClassService : IClassService
    {
        private readonly IDbContextFactory<AppDbContext> _dbContextFactory;

        /// <summary>
        /// Initializes a new instance.
        /// </summary>
        /// <param name="dbContextFactory">Creates a short-lived database context for each operation.</param>
        public ClassService(IDbContextFactory<AppDbContext> dbContextFactory)
        {
            _dbContextFactory = dbContextFactory;
        }

        /// <inheritdoc/>
        public async Task<Student> AddStudentToSchoolClassAsync(Guid schoolClassId, string firstName, string lastName, string? generalNotes = null)
        {
            await using AppDbContext dbContext = await _dbContextFactory.CreateDbContextAsync();
            Student student = new(firstName, lastName, schoolClassId, generalNotes);
            dbContext.Students.Add(student);
            await dbContext.SaveChangesAsync();
            return student;
        }

        /// <inheritdoc/>
        public async Task<SchoolClass> CreateClassAsync(string name, string schoolYear)
        {
            await using AppDbContext dbContext = await _dbContextFactory.CreateDbContextAsync();
            SchoolClass schoolClass = new(name, schoolYear);
            dbContext.SchoolClasses.Add(schoolClass);
            await dbContext.SaveChangesAsync();
            return schoolClass;
        }

        /// <inheritdoc/>
        public async Task<SchoolClass?> DeleteClassAsync(Guid classId)
        {
            await using AppDbContext dbContext = await _dbContextFactory.CreateDbContextAsync();
            // Loading the students and their dependent rows lets EF Core delete them itself,
            // instead of relying only on the database cascade.
            SchoolClass? schoolClass = await dbContext.SchoolClasses
                .AsSplitQuery()
                .Include(c => c.Students)
                    .ThenInclude(s => s.Assessments)
                .Include(c => c.Students)
                    .ThenInclude(s => s.SubjectNotes)
                .FirstOrDefaultAsync(c => c.Id == classId);

            if (schoolClass == null)
            {
                return null;
            }

            dbContext.SchoolClasses.Remove(schoolClass);
            await dbContext.SaveChangesAsync();
            return schoolClass;
        }

        /// <inheritdoc/>
        public async Task<List<SchoolClass>> GetAllClassesAsync()
        {
            await using AppDbContext dbContext = await _dbContextFactory.CreateDbContextAsync();
            return await dbContext.SchoolClasses
                .AsNoTracking()
                .Include(c => c.Students)
                .OrderBy(c => c.Name)
                .ToListAsync();
        }

        /// <inheritdoc/>
        public async Task<Student?> GetStudentDetailsAsync(Guid studentId)
        {
            await using AppDbContext dbContext = await _dbContextFactory.CreateDbContextAsync();
            return await dbContext.Students
                .AsNoTracking()
                .AsSplitQuery()
                .Include(s => s.SchoolClass)
                .Include(s => s.Assessments)
                .Include(s => s.SubjectNotes)
                .FirstOrDefaultAsync(s => s.Id == studentId);
        }

        /// <inheritdoc/>
        public async Task<List<Student>> SearchStudentAsync(string searchTerm)
        {
            if (string.IsNullOrWhiteSpace(searchTerm))
            {
                return [];
            }

            string term = searchTerm.Trim();
            string escapedTerm = term
                .Replace("\\", "\\\\", StringComparison.Ordinal)
                .Replace("%", "\\%", StringComparison.Ordinal)
                .Replace("_", "\\_", StringComparison.Ordinal);

            await using AppDbContext dbContext = await _dbContextFactory.CreateDbContextAsync();

            return await dbContext.Students
                .AsNoTracking()
                .Include(s => s.SchoolClass)
                .Where(s => EF.Functions.Like(s.FirstName, $"%{escapedTerm}%", "\\") ||
                            EF.Functions.Like(s.LastName, $"%{escapedTerm}%", "\\"))
                .OrderBy(s => s.LastName)
                .ThenBy(s => s.FirstName)
                .ToListAsync();
        }

        /// <inheritdoc/>
        public async Task<List<Student>> GetStudentsByClassIdAsync(Guid classId)
        {
            await using AppDbContext dbContext = await _dbContextFactory.CreateDbContextAsync();
            return await dbContext.Students
                .AsNoTracking()
                .Include(s => s.Assessments)
                .Where(s => s.SchoolClassId == classId)
                .OrderBy(s => s.LastName)
                .ThenBy(s => s.FirstName)
                .ToListAsync();
        }

        /// <inheritdoc/>
        public async Task<List<Subject>> GetAllSubjectsAsync()
        {
            await using AppDbContext dbContext = await _dbContextFactory.CreateDbContextAsync();
            return await dbContext.Subjects
                .AsNoTracking()
                .OrderBy(s => s.Name)
                .ToListAsync();
        }

        /// <inheritdoc/>
        public async Task<Subject> CreateSubjectAsync(string name, string code)
        {
            await using AppDbContext dbContext = await _dbContextFactory.CreateDbContextAsync();
            Subject subject = new(name, code);
            dbContext.Subjects.Add(subject);
            await dbContext.SaveChangesAsync();
            return subject;
        }

        /// <inheritdoc/>
        public async Task<Student?> RemoveStudentFromClassAsync(Guid schoolClassId, Guid studentId)
        {
            await using AppDbContext dbContext = await _dbContextFactory.CreateDbContextAsync();
            Student? student = await dbContext.Students
                .AsSplitQuery()
                .Include(s => s.Assessments)
                .Include(s => s.SubjectNotes)
                .FirstOrDefaultAsync(s => s.Id == studentId && s.SchoolClassId == schoolClassId);

            if (student == null)
            {
                return null;
            }

            dbContext.Students.Remove(student);
            await dbContext.SaveChangesAsync();
            return student;
        }

        /// <inheritdoc/>
        public async Task<Student?> UpdateStudentGeneralNotesAsync(Guid studentId, string? generalNotes)
        {
            await using AppDbContext dbContext = await _dbContextFactory.CreateDbContextAsync();
            Student? student = await dbContext.Students.FirstOrDefaultAsync(s => s.Id == studentId);
            if (student == null)
            {
                return null;
            }

            student.UpdateGeneralNotes(generalNotes);
            await dbContext.SaveChangesAsync();
            return student;
        }
    }
}
