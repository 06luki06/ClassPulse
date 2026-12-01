using At.luki0606.ClassPulse.Data.Entities;
using At.luki0606.ClassPulse.Services;

namespace At.luki0606.ClassPulse.Tests.Stubs
{
    internal sealed class ClassServiceStub : IClassService
    {
        private readonly List<SchoolClass> _schoolClasses = [];
        private readonly List<Subject> _subjects = [];
        private readonly Dictionary<Guid, List<Student>> _classStudentsMap = [];

        private readonly List<TaskCompletionSource> _heldReads = [];

        // While set, the reads that pages load with wait until ReleaseHeldReads, so a test can make two loads overlap.
        public bool HoldReads { get; set; }

        // When set, the reads that pages load with throw this exception.
        public Exception? ReadException { get; set; }

        public Task<SchoolClass> CreateClassAsync(string name, string schoolYear)
        {
            SchoolClass schoolClass = new(name, schoolYear);
            _schoolClasses.Add(schoolClass);
            _classStudentsMap[schoolClass.Id] = [];
            return Task.FromResult(schoolClass);
        }

        public async Task<List<SchoolClass>> GetAllClassesAsync()
        {
            await BeforeReadAsync();
            return _schoolClasses.ToList();
        }

        public Task<SchoolClass?> DeleteClassAsync(Guid classId)
        {
            SchoolClass? schoolClass = _schoolClasses.FirstOrDefault(c => c.Id == classId);
            if (schoolClass != null)
            {
                _schoolClasses.Remove(schoolClass);
            }

            return Task.FromResult(schoolClass);
        }

        public Task<Student> AddStudentToSchoolClassAsync(Guid schoolClassId, string firstName, string lastName, string? generalNotes = null)
        {
            if (!_classStudentsMap.TryGetValue(schoolClassId, out List<Student>? value))
            {
                value = [];
                _classStudentsMap[schoolClassId] = value;
            }

            Student student = new(firstName, lastName, schoolClassId, generalNotes);
            value.Add(student);

            return Task.FromResult(student);
        }

        public async Task<Student?> GetStudentDetailsAsync(Guid studentId)
        {
            await BeforeReadAsync();
            return _classStudentsMap.Values
                .SelectMany(list => list)
                .FirstOrDefault(s => s.Id == studentId);
        }

        public Task<List<Student>> SearchStudentAsync(string searchTerm)
        {
            if (string.IsNullOrWhiteSpace(searchTerm))
            {
                return Task.FromResult(new List<Student>());
            }

            List<Student> results = [.. _schoolClasses
                .SelectMany(c => c.Students ?? Enumerable.Empty<Student>())
                .Where(s => s.FirstName!.Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ||
                            s.LastName!.Contains(searchTerm, StringComparison.OrdinalIgnoreCase))];

            return Task.FromResult(results);
        }

        public async Task<List<Student>> GetStudentsByClassIdAsync(Guid classId)
        {
            await BeforeReadAsync();
            if (_classStudentsMap.TryGetValue(classId, out List<Student>? students))
            {
                return [.. students];
            }

            return [];
        }

        public async Task<List<Subject>> GetAllSubjectsAsync()
        {
            await BeforeReadAsync();
            return _subjects;
        }

        public Task<Subject> CreateSubjectAsync(string name, string code)
        {
            Subject subject = new(name, code);
            _subjects.Add(subject);
            return Task.FromResult(subject);
        }

        public Task<Student?> RemoveStudentFromClassAsync(Guid schoolClassId, Guid studentId)
        {
            if (_classStudentsMap.TryGetValue(schoolClassId, out List<Student>? students))
            {
                Student? student = students.FirstOrDefault(s => s.Id == studentId);
                if (student != null)
                {
                    students.Remove(student);
                    return Task.FromResult<Student?>(student);
                }
            }

            return Task.FromResult<Student?>(null);
        }

        public Task<Student?> UpdateStudentGeneralNotesAsync(Guid studentId, string? generalNotes)
        {
            Student? student = _classStudentsMap.Values
                .SelectMany(list => list)
                .FirstOrDefault(s => s.Id == studentId);

            student?.UpdateGeneralNotes(generalNotes);

            return Task.FromResult(student);
        }

        private async Task BeforeReadAsync()
        {
            if (ReadException != null)
            {
                throw ReadException;
            }

            if (HoldReads)
            {
                TaskCompletionSource heldRead = new();
                _heldReads.Add(heldRead);
                await heldRead.Task;
            }
        }

        // Releases the held reads one at a time, in the order they started. Each continuation runs on the calling thread
        // until its next await, like on the UI thread, so the result does not depend on thread timing. Later reads are not held.
        public void ReleaseHeldReads()
        {
            HoldReads = false;
            List<TaskCompletionSource> heldReads = [.. _heldReads];
            _heldReads.Clear();
            foreach (TaskCompletionSource heldRead in heldReads)
            {
                heldRead.SetResult();
            }
        }
    }
}
