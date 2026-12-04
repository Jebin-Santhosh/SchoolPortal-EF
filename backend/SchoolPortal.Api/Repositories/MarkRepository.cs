using Microsoft.EntityFrameworkCore;
using SchoolPortal.Api.Data;
using SchoolPortal.Api.Dtos;
using SchoolPortal.Api.Entities;

namespace SchoolPortal.Api.Repositories;

public class MarkRepository : IMarkRepository
{
    private readonly SchoolDbContext _db;

    public MarkRepository(SchoolDbContext db) => _db = db;

    public List<MarkDto> GetAll() => Query().OrderBy(m => m.MarkId).ToList();

    public MarkDto? GetById(int id) => Query().FirstOrDefault(m => m.MarkId == id);

    public int Add(MarkRequest r)
    {
        var m = new Mark { StudentId = r.StudentId, SubjectId = r.SubjectId, Score = r.Score, EnteredBy = r.EnteredBy };
        _db.Marks.Add(m);
        _db.SaveChanges();
        return m.MarkId;
    }

    public bool Update(int id, MarkRequest r)
    {
        var m = _db.Marks.Find(id);
        if (m == null) return false;
        m.StudentId = r.StudentId;
        m.SubjectId = r.SubjectId;
        m.Score = r.Score;
        m.EnteredBy = r.EnteredBy;
        m.UpdatedAt = DateTime.UtcNow;
        _db.SaveChanges();
        return true;
    }

    public bool Delete(int id) => _db.Marks.Where(m => m.MarkId == id).ExecuteDelete() > 0;

    private IQueryable<MarkDto> Query() => _db.Marks.Select(m => new MarkDto
    {
        MarkId = m.MarkId,
        StudentId = m.StudentId,
        StudentName = m.Student.FullName,
        SubjectId = m.SubjectId,
        SubjectName = m.Subject.SubjectName,
        Score = m.Score,
        EnteredBy = m.EnteredBy,
        UpdatedAt = DateTime.SpecifyKind(m.UpdatedAt, DateTimeKind.Utc)
    });
}