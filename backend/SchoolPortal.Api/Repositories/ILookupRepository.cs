using SchoolPortal.Api.Dtos;

namespace SchoolPortal.Api.Repositories;

public interface ILookupRepository
{
    List<SubjectDto> GetSubjects();
    List<StudentOption> GetStudents();
}