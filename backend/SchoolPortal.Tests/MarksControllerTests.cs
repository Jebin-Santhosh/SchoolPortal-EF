using System.Reflection;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Moq;
using SchoolPortal.Api.Controllers;
using SchoolPortal.Api.Dtos;
using SchoolPortal.Api.Services;

namespace SchoolPortal.Tests;

public class MarksControllerTests
{
    private static MarksController Make(Mock<IMarkService> svc, int uid = 7, string role = "Teacher")
    {
        var c = new MarksController(svc.Object);
        var user = new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, uid.ToString()),
            new Claim(ClaimTypes.Role, role)
        }, "Test"));
        c.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = user } };
        return c;
    }

    [Fact]
    public void GetById_Existing_Returns200WithMark()
    {
        var svc = new Mock<IMarkService>();
        svc.Setup(x => x.GetById(1)).Returns(new MarkDto { MarkId = 1, Score = 90 });

        var res = Make(svc).GetById(1);

        var ok = Assert.IsType<OkObjectResult>(res);
        Assert.Equal(90, ((MarkDto)ok.Value!).Score);
    }

    [Fact]
    public void GetById_Missing_Returns404()
    {
        var svc = new Mock<IMarkService>();
        svc.Setup(x => x.GetById(99)).Returns((MarkDto?)null);

        Assert.IsType<NotFoundResult>(Make(svc).GetById(99));
    }

    [Fact]
    public void Add_TakesEnteredByFromToken_AndReturns201()
    {
        var svc = new Mock<IMarkService>();
        svc.Setup(x => x.Add(It.IsAny<MarkRequest>())).Returns(5);
        svc.Setup(x => x.GetById(5)).Returns(new MarkDto { MarkId = 5 });

        var res = Make(svc, uid: 7).Add(new MarkRequest { StudentId = 2, SubjectId = 1, Score = 80, EnteredBy = 999 });

        Assert.IsType<CreatedAtActionResult>(res);
        svc.Verify(x => x.Add(It.Is<MarkRequest>(r => r.EnteredBy == 7)), Times.Once);
    }

    [Fact]
    public void Add_InvalidInput_Returns400()
    {
        var svc = new Mock<IMarkService>();
        svc.Setup(x => x.Add(It.IsAny<MarkRequest>())).Throws(new ArgumentException("Score must be between 0 and 100"));

        var res = Make(svc).Add(new MarkRequest { StudentId = 2, SubjectId = 1, Score = 150 });

        var bad = Assert.IsType<BadRequestObjectResult>(res);
        Assert.Equal("Score must be between 0 and 100", bad.Value);
    }

    [Fact]
    public void Add_UnexpectedDatabaseError_IsNotSwallowed()
    {
        var svc = new Mock<IMarkService>();
        svc.Setup(x => x.Add(It.IsAny<MarkRequest>())).Throws(new DbUpdateException("Database unavailable"));

        Assert.Throws<DbUpdateException>(() => Make(svc).Add(new MarkRequest { StudentId = 2, SubjectId = 1, Score = 80 }));
    }

    [Fact]
    public void Delete_Missing_Returns404()
    {
        var svc = new Mock<IMarkService>();
        svc.Setup(x => x.Delete(42)).Returns(false);

        Assert.IsType<NotFoundResult>(Make(svc).Delete(42));
    }

    [Theory]
    [InlineData(nameof(MarksController.Add))]
    [InlineData(nameof(MarksController.Update))]
    [InlineData(nameof(MarksController.Delete))]
    public void WriteEndpoints_AreRestrictedToTeachers(string name)
    {
        var a = typeof(MarksController).GetMethod(name)!.GetCustomAttribute<AuthorizeAttribute>();

        Assert.NotNull(a);
        Assert.Equal("Teacher", a!.Roles);
    }

    [Theory]
    [InlineData(nameof(MarksController.GetAll))]
    [InlineData(nameof(MarksController.GetById))]
    public void ReadEndpoints_NeedLogin_ButAllowAnyRole(string name)
    {
        Assert.NotNull(typeof(MarksController).GetCustomAttribute<AuthorizeAttribute>());
        Assert.Null(typeof(MarksController).GetMethod(name)!.GetCustomAttribute<AuthorizeAttribute>());
    }
}