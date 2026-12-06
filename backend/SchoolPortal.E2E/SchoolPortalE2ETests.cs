using OpenQA.Selenium;
using SchoolPortal.E2E.Pages;
using Xunit;

namespace SchoolPortal.E2E;

[Trait("Category", "E2E")]
public class SchoolPortalE2ETests : IClassFixture<E2EFixture>, IDisposable
{
    private readonly E2EFixture _fx;
    private readonly IWebDriver _d;

    public SchoolPortalE2ETests(E2EFixture fx)
    {
        _fx = fx;
        _d = fx.CreateDriver();
    }

    public void Dispose() => _d.Quit();

    private MarksPage LoginAs(string email, string password = E2EFixture.Password)
    {
        new LoginPage(_d).Open(_fx.BaseUrl).SignIn(email, password);
        var m = new MarksPage(_d);
        m.WaitForPath("/marks");
        return m;
    }

    [Fact]
    public void Student_can_register_log_in_and_receives_a_jwt_in_session_storage()
    {
        var email = $"uistudent{_fx.Run}@e2e.test";
        var reg = new RegisterPage(_d).Open(_fx.BaseUrl);

        reg.Register($"UI Student {_fx.Run}", email, "Student", E2EFixture.Password);

        Assert.Contains("Registered successfully", reg.Status);
        reg.WaitForPath("/login");

        var marks = LoginAs(email);

        Assert.Equal("Student", marks.Badge);
        var token = marks.SessionToken;
        Assert.NotNull(token);
        Assert.Equal(3, token!.Split('.').Length);
        Assert.Equal(0, marks.LocalStorageCount);
    }

    [Fact]
    public void Teacher_registration_requires_admin_approval_before_login()
    {
        var name = $"UI Teacher {_fx.Run}";
        var email = $"uiteacher{_fx.Run}@e2e.test";
        var reg = new RegisterPage(_d).Open(_fx.BaseUrl);

        reg.Register(name, email, "Teacher", E2EFixture.Password);

        Assert.Contains("admin must approve", reg.Status);
        reg.WaitForPath("/login");

        var login = new LoginPage(_d);
        login.SignIn(email, E2EFixture.Password);
        Assert.Contains("awaiting admin approval", login.Alert);

        login.Open(_fx.BaseUrl).SignIn(_fx.AdminEmail, _fx.AdminPassword);
        var admin = new AdminPage(_d);
        admin.WaitForPath("/admin");
        admin.Approve(name);
        Assert.Contains("approved", admin.Status);
        admin.LogOut();
        admin.WaitForPath("/login");

        var marks = LoginAs(email);
        Assert.Equal("Teacher", marks.Badge);
    }

    [Fact]
    public void Teacher_can_create_edit_and_delete_a_mark()
    {
        var marks = LoginAs(_fx.TeacherEmail);
        marks.WaitForAddButton();

        marks.AddMark(_fx.StudentName, "Physics", 88);
        Assert.Equal("88", marks.ScoreOf(_fx.StudentName, "Physics"));

        marks.EditScore(_fx.StudentName, "Physics", 95);
        Assert.Contains("Mark updated", marks.Status);
        Assert.Equal("95", marks.ScoreOf(_fx.StudentName, "Physics"));

        marks.Delete(_fx.StudentName, "Physics");
        marks.WaitRowGone(_fx.StudentName, "Physics");
        Assert.Contains("Mark deleted", marks.Status);
    }

    [Fact]
    public void Student_has_read_only_access()
    {
        var marks = LoginAs(_fx.StudentEmail);

        marks.WaitRow(_fx.StudentName, "Mathematics");

        Assert.True(marks.HasReadOnlyNote);
        Assert.False(marks.HasAddButton);
        Assert.Equal(0, marks.EditButtons);
        Assert.Equal(0, marks.DeleteButtons);

        _d.Navigate().GoToUrl(_fx.BaseUrl + "/admin");
        marks.WaitForPath("/marks");
    }

    [Fact]
    public void Logout_ends_the_session()
    {
        var marks = LoginAs(_fx.TeacherEmail);
        Assert.NotNull(marks.SessionToken);

        marks.LogOut();
        marks.WaitForPath("/login");
        Assert.Null(marks.SessionToken);

        _d.Navigate().GoToUrl(_fx.BaseUrl + "/marks");
        marks.WaitForPath("/login");
    }
}
