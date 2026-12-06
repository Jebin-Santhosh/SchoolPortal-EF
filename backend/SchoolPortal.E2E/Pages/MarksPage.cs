using OpenQA.Selenium;

namespace SchoolPortal.E2E.Pages;

public class MarksPage : Page
{
    public MarksPage(IWebDriver d) : base(d) { }

    public string Badge => Find(By.CssSelector(".topbar .badge")).Text;
    public bool HasAddButton => D.FindElements(By.CssSelector(".add-btn")).Count > 0;
    public int EditButtons => D.FindElements(By.CssSelector(".edit-btn")).Count;
    public int DeleteButtons => D.FindElements(By.CssSelector(".delete-btn")).Count;
    public bool HasReadOnlyNote => D.FindElements(By.CssSelector(".readonly-note")).Count > 0;

    public void WaitForAddButton() => Find(By.CssSelector(".add-btn"));

    public IWebElement WaitRow(string student, string subject) => W.Until(_ => Row(student, subject))!;

    public void WaitRowGone(string student, string subject) => W.Until(_ => Row(student, subject) == null);

    public string ScoreOf(string student, string subject) => WaitRow(student, subject).FindElements(By.TagName("td"))[2].Text;

    public void AddMark(string student, string subject, int score)
    {
        Find(By.CssSelector(".add-btn")).Click();
        Select(By.Id("student"), student);
        Select(By.Id("subject"), subject);
        Type(By.Id("score"), score.ToString());
        Find(By.CssSelector("form button[type=submit]")).Click();
    }

    public void EditScore(string student, string subject, int score)
    {
        WaitRow(student, subject).FindElement(By.CssSelector(".edit-btn")).Click();
        Type(By.Id("score"), score.ToString());
        Find(By.CssSelector("form button[type=submit]")).Click();
    }

    public void Delete(string student, string subject)
    {
        WaitRow(student, subject).FindElement(By.CssSelector(".delete-btn")).Click();
        W.Until(d =>
        {
            try { return d.SwitchTo().Alert(); }
            catch (NoAlertPresentException) { return null; }
        })!.Accept();
    }

    private IWebElement? Row(string student, string subject) => D
        .FindElements(By.CssSelector("tbody tr"))
        .FirstOrDefault(r => r.Text.Contains(student) && r.Text.Contains(subject));
}
