using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SchoolPortal.Api.Dtos;
using SchoolPortal.Api.Services;

namespace SchoolPortal.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class MarksController : ControllerBase
{
    private readonly IMarkService _svc;

    public MarksController(IMarkService svc) => _svc = svc;

    [HttpGet]
    public IActionResult GetAll() => Ok(_svc.GetAll());

    [HttpGet("{id}")]
    public IActionResult GetById(int id)
    {
        var m = _svc.GetById(id);
        return m == null ? NotFound() : Ok(m);
    }

    [HttpPost]
    [Authorize(Roles = "Teacher")]
    public IActionResult Add(MarkRequest req) => Run(() =>
    {
        req.EnteredBy = CurrentUserId();
        var id = _svc.Add(req);
        return CreatedAtAction(nameof(GetById), new { id }, _svc.GetById(id));
    });

    [HttpPut("{id}")]
    [Authorize(Roles = "Teacher")]
    public IActionResult Update(int id, MarkRequest req) => Run(() =>
    {
        req.EnteredBy = CurrentUserId();
        return _svc.Update(id, req) ? Ok(_svc.GetById(id)) : NotFound();
    });

    [HttpDelete("{id}")]
    [Authorize(Roles = "Teacher")]
    public IActionResult Delete(int id) => _svc.Delete(id) ? NoContent() : NotFound();

    private int CurrentUserId() => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private IActionResult Run(Func<IActionResult> f)
    {
        try { return f(); }
        catch (ArgumentException e) { return BadRequest(e.Message); }
        catch (DbUpdateException e) when (e.InnerException is SqlException { Number: 2627 or 2601 }) { return Conflict("This student already has a mark for this subject"); }
        catch (DbUpdateException e) when (e.InnerException is SqlException { Number: 547 }) { return BadRequest("Student, subject or teacher does not exist"); }
    }
}