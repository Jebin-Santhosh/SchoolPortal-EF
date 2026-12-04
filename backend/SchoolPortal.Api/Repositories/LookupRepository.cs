using SchoolPortal.Api.Data;
using SchoolPortal.Api.Dtos;

namespace SchoolPortal.Api.Repositories;

public class LookupRepository : ILookupRepository
{
    private readonly SchoolDbContext _db;

    public LookupRepository(SchoolDbContext db) => _db = db;

    public List<SubjectDto> GetSubjects() => _db.Subjects
        .OrderBy(s => s.SubjectName)
        .Select(s => new SubjectDto { SubjectId = s.SubjectId, SubjectName = s.SubjectName })
        .ToList();

    public List<StudentOption> GetStudents() => _db.Users
        .Where(u => u.Designation == "Student" && u.Status == "Approved")
        .OrderBy(u => u.FullName)
        .Select(u => new StudentOption { UserId = u.UserId, FullName = u.FullName })
        .ToList();
}