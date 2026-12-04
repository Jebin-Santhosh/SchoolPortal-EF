using System.Reflection;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using SchoolPortal.Api.Controllers;
using SchoolPortal.Api.Repositories;

namespace SchoolPortal.Tests;

public class AdminControllerTests
{
    private static AdminController Make(Mock<IUserRepository> repo)
    {
        var c = new AdminController(repo.Object);
        var user = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, "1"), new Claim(ClaimTypes.Role, "Admin") }, "Test"));
        c.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = user } };
        return c;
    }

    [Fact]
    public void WholeController_IsAdminOnly()
    {
        var a = typeof(AdminController).GetCustomAttribute<AuthorizeAttribute>();

        Assert.Equal("Admin", a!.Roles);
    }

    [Fact]
    public void Approve_RecordsWhichAdminApproved_Returns204()
    {
        var repo = new Mock<IUserRepository>();
        repo.Setup(x => x.SetTeacherStatus(5, "Approved", 1)).Returns(true);

        Assert.IsType<NoContentResult>(Make(repo).Approve(5));
        repo.Verify(x => x.SetTeacherStatus(5, "Approved", 1), Times.Once);
    }

    [Fact]
    public void Approve_NotAPendingTeacher_Returns404()
    {
        var repo = new Mock<IUserRepository>();
        repo.Setup(x => x.SetTeacherStatus(9, "Approved", 1)).Returns(false);

        Assert.IsType<NotFoundResult>(Make(repo).Approve(9));
    }
}