using Microsoft.EntityFrameworkCore;
using SchoolPortal.Api.Data;
using SchoolPortal.Api.Dtos;
using SchoolPortal.Api.Entities;

namespace SchoolPortal.Api.Repositories;

public class UserRepository : IUserRepository
{
    private readonly SchoolDbContext _db;

    public UserRepository(SchoolDbContext db) => _db = db;

    public User? GetByEmail(string email) => _db.Users.AsNoTracking().FirstOrDefault(u => u.Email == email);

    public User? GetById(int id) => _db.Users.AsNoTracking().FirstOrDefault(u => u.UserId == id);

    public int Add(User u)
    {
        _db.Users.Add(u);
        _db.SaveChanges();
        return u.UserId;
    }

    public bool AdminExists() => _db.Users.Any(u => u.Designation == "Admin");

    public List<PendingTeacher> GetPendingTeachers() => _db.Users
        .Where(u => u.Designation == "Teacher" && u.Status == "Pending")
        .OrderBy(u => u.CreatedAt)
        .Select(u => new PendingTeacher
        {
            UserId = u.UserId,
            FullName = u.FullName,
            Email = u.Email,
            DateOfBirth = u.DateOfBirth,
            CreatedAt = DateTime.SpecifyKind(u.CreatedAt, DateTimeKind.Utc)
        })
        .ToList();

    public bool SetTeacherStatus(int id, string status, int adminId) => _db.Users
        .Where(u => u.UserId == id && u.Designation == "Teacher" && u.Status == "Pending")
        .ExecuteUpdate(s => s
            .SetProperty(u => u.Status, status)
            .SetProperty(u => u.ReviewedBy, (int?)adminId)
            .SetProperty(u => u.ReviewedAt, (DateTime?)DateTime.UtcNow)) > 0;
}