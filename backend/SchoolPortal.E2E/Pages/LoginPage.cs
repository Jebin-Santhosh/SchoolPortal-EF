using OpenQA.Selenium;

namespace SchoolPortal.E2E.Pages;

public class LoginPage : Page
{
    public LoginPage(IWebDriver d) : base(d) { }

    public LoginPage Open(string baseUrl)
    {
        D.Navigate().GoToUrl(baseUrl + "/login");
        return this;
    }

    public void SignIn(string email, string password)
    {
        Type(By.Id("email"), email);
        Type(By.Id("password"), password);
        Find(By.CssSelector("button[type=submit]")).Click();
    }
}
