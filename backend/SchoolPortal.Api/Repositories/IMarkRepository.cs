using SchoolPortal.Api.Dtos;

namespace SchoolPortal.Api.Repositories;

public interface IMarkRepository
{
    List<MarkDto> GetAll();
    MarkDto? GetById(int id);
    int Add(MarkRequest m);
    bool Update(int id, MarkRequest m);
    bool Delete(int id);
}