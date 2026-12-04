using SchoolPortal.Api.Dtos;
using SchoolPortal.Api.Entities;

namespace SchoolPortal.Api.Repositories;

public interface IUserRepository
{
    User? GetByEmail(string email);
    User? GetById(int id);
    int Add(User u);
    bool AdminExists();
    List<PendingTeacher> GetPendingTeachers();
    bool SetTeacherStatus(int id, string status, int adminId);
}