using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.Extensions.Configuration;
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using Xunit;

namespace SchoolPortal.E2E;

public class E2EFixture : IAsyncLifetime
{
    public const string Password = "E2eTest123!";

    public string BaseUrl { get; }
    public string AdminEmail { get; }
    public string AdminPassword { get; }
    public string Run { get; } = DateTime.Now.ToString("MMddHHmmss");
    public string StudentName => $"E2E Student {Run}";
    public string StudentEmail => $"student{Run}@e2e.test";
    public string TeacherName => $"E2E Teacher {Run}";
    public string TeacherEmail => $"teacher{Run}@e2e.test";

    private readonly bool _headless;
    private readonly HttpClient _http;

    public E2EFixture()
    {
        var cfg = new ConfigurationBuilder()
            .AddUserSecrets<E2EFixture>(optional: true)
            .AddEnvironmentVariables()
            .Build();
        BaseUrl = cfg["E2E:BaseUrl"] ?? "http://localhost:5173";
        AdminEmail = cfg["E2E:AdminEmail"] ?? throw new InvalidOperationException("Set E2E:AdminEmail with 'dotnet user-secrets' or the E2E__AdminEmail environment variable.");
        AdminPassword = cfg["E2E:AdminPassword"] ?? throw new InvalidOperationException("Set E2E:AdminPassword with 'dotnet user-secrets' or the E2E__AdminPassword environment variable.");
        _headless = cfg["E2E:Headless"] == "true";
        _http = new HttpClient { BaseAddress = new Uri(BaseUrl) };
    }

    public async Task InitializeAsync()
    {
        var studentId = await Register(StudentName, StudentEmail, "Student");
        var teacherId = await Register(TeacherName, TeacherEmail, "Teacher");
        var admin = await Login(AdminEmail, AdminPassword);
        await Send(HttpMethod.Put, $"/api/admin/teachers/{teacherId}/approve", admin);
        var teacher = await Login(TeacherEmail, Password);
        await Send(HttpMethod.Post, "/api/marks", teacher, new { studentId, subjectId = 1, score = 77 });
    }

    public Task DisposeAsync()
    {
        _http.Dispose();
        return Task.CompletedTask;
    }

    public IWebDriver CreateDriver()
    {
        var o = new ChromeOptions();
        if (_headless) o.AddArgument("--headless=new");
        o.AddArgument("--window-size=1400,900");
        return new ChromeDriver(o);
    }

    private async Task<int> Register(string name, string email, string role)
    {
        var r = await _http.PostAsJsonAsync("/api/auth/register", new { fullName = name, dateOfBirth = "2000-01-15", designation = role, email, password = Password });
        r.EnsureSuccessStatusCode();
        return (await r.Content.ReadFromJsonAsync<RegisterResult>())!.UserId;
    }

    private async Task<string> Login(string email, string password)
    {
        var r = await _http.PostAsJsonAsync("/api/auth/login", new { email, password });
        r.EnsureSuccessStatusCode();
        return (await r.Content.ReadFromJsonAsync<TokenResult>())!.AccessToken;
    }

    private async Task Send(HttpMethod m, string url, string token, object? body = null)
    {
        using var req = new HttpRequestMessage(m, url);
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (body != null) req.Content = JsonContent.Create(body);
        (await _http.SendAsync(req)).EnsureSuccessStatusCode();
    }

    private record RegisterResult(int UserId, string Message);

    private record TokenResult(string AccessToken);
}
