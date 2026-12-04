using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolPortal.Api.Repositories;

namespace SchoolPortal.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class LookupsController : ControllerBase
{
    private readonly ILookupRepository _repo;

    public LookupsController(ILookupRepository repo) => _repo = repo;

    [HttpGet("subjects")]
    public IActionResult Subjects() => Ok(_repo.GetSubjects());

    [HttpGet("students")]
    [Authorize(Roles = "Teacher")]
    public IActionResult Students() => Ok(_repo.GetStudents());
}