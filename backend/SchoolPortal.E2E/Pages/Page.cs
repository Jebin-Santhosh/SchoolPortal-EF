using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;

namespace SchoolPortal.E2E.Pages;

public abstract class Page
{
    protected readonly IWebDriver D;
    protected readonly WebDriverWait W;

    protected Page(IWebDriver d)
    {
        D = d;
        W = new WebDriverWait(d, TimeSpan.FromSeconds(10));
        W.IgnoreExceptionTypes(typeof(StaleElementReferenceException));
    }

    public string Alert => Find(By.CssSelector("[role=alert]")).Text;
    public string Status => Find(By.CssSelector("[role=status]")).Text;
    public string Path => new Uri(D.Url).AbsolutePath;
    public string? SessionToken => (string?)Js("return sessionStorage.getItem('accessToken')");
    public long LocalStorageCount => (long)Js("return localStorage.length")!;

    public void WaitForPath(string path) => W.Until(_ => Path == path);

    public void LogOut() => Find(By.XPath("//button[text()='Log out']")).Click();

    protected IWebElement Find(By by) => W.Until(d =>
    {
        var e = d.FindElement(by);
        return e.Displayed ? e : null;
    })!;

    protected void Type(By by, string text)
    {
        var e = Find(by);
        e.SendKeys(Keys.Control + "a");
        e.SendKeys(text);
    }

    protected void Select(By by, string text)
    {
        W.Until(d => new SelectElement(d.FindElement(by)).Options.Any(o => o.Text == text));
        new SelectElement(Find(by)).SelectByText(text);
    }

    protected void SetReactValue(By by, string value) => Js(
        "const e = arguments[0];" +
        "Object.getOwnPropertyDescriptor(HTMLInputElement.prototype, 'value').set.call(e, arguments[1]);" +
        "e.dispatchEvent(new Event('input', { bubbles: true }));",
        Find(by), value);

    protected object? Js(string script, params object[] args) => ((IJavaScriptExecutor)D).ExecuteScript(script, args);
}
