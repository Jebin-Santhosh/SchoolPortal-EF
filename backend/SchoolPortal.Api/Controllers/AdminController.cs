using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolPortal.Api.Repositories;

namespace SchoolPortal.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public class AdminController : ControllerBase
{
    private readonly IUserRepository _repo;

    public AdminController(IUserRepository repo) => _repo = repo;

    [HttpGet("pending-teachers")]
    public IActionResult PendingTeachers() => Ok(_repo.GetPendingTeachers());

    [HttpPut("teachers/{id}/approve")]
    public IActionResult Approve(int id) => _repo.SetTeacherStatus(id, "Approved", AdminId()) ? NoContent() : NotFound();

    [HttpPut("teachers/{id}/reject")]
    public IActionResult Reject(int id) => _repo.SetTeacherStatus(id, "Rejected", AdminId()) ? NoContent() : NotFound();

    private int AdminId() => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}