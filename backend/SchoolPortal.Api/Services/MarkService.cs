using SchoolPortal.Api.Dtos;
using SchoolPortal.Api.Repositories;

namespace SchoolPortal.Api.Services;

public class MarkService : IMarkService
{
    private readonly IMarkRepository _repo;

    public MarkService(IMarkRepository repo) => _repo = repo;

    public List<MarkDto> GetAll() => _repo.GetAll();

    public MarkDto? GetById(int id) => id <= 0 ? null : _repo.GetById(id);

    public int Add(MarkRequest m)
    {
        Validate(m);
        return _repo.Add(m);
    }

    public bool Update(int id, MarkRequest m)
    {
        if (id <= 0) return false;
        Validate(m);
        return _repo.Update(id, m);
    }

    public bool Delete(int id) => id > 0 && _repo.Delete(id);

    private static void Validate(MarkRequest? m)
    {
        if (m == null) throw new ArgumentException("Request body is required");
        if (m.StudentId <= 0 || m.SubjectId <= 0 || m.EnteredBy <= 0) throw new ArgumentException("StudentId, SubjectId and EnteredBy must be positive");
        if (m.Score < 0 || m.Score > 100) throw new ArgumentException("Score must be between 0 and 100");
    }
}