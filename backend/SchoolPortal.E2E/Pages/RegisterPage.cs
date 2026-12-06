using OpenQA.Selenium;

namespace SchoolPortal.E2E.Pages;

public class RegisterPage : Page
{
    public RegisterPage(IWebDriver d) : base(d) { }

    public RegisterPage Open(string baseUrl)
    {
        D.Navigate().GoToUrl(baseUrl + "/register");
        return this;
    }

    public void Register(string name, string email, string role, string password)
    {
        Type(By.Id("fullName"), name);
        SetReactValue(By.Id("dob"), "2000-01-15");
        Select(By.Id("designation"), role);
        Type(By.Id("email"), email);
        Type(By.Id("password"), password);
        Find(By.CssSelector("button[type=submit]")).Click();
    }
}
