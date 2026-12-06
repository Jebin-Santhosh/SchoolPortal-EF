using OpenQA.Selenium;

namespace SchoolPortal.E2E.Pages;

public class AdminPage : Page
{
    public AdminPage(IWebDriver d) : base(d) { }

    public void Approve(string name) => W
        .Until(d => d.FindElements(By.CssSelector("tbody tr")).FirstOrDefault(r => r.Text.Contains(name)))!
        .FindElement(By.CssSelector(".approve-btn"))
        .Click();
}
