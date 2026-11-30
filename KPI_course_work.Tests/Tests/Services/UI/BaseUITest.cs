using KPI_course_work.Data;
using Microsoft.EntityFrameworkCore;
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Support.UI;
using System.Net.Sockets;
using KPI_course_work.Models;

namespace KPI_course_work.Tests.UI
{
    public abstract class BaseUITest : IDisposable
    {
        protected const string BaseUrl = "http://localhost:5218";
        protected const string CreateUrl = $"{BaseUrl}/Tests/Create";
        protected const string TestsIndexUrl = $"{BaseUrl}/Tests";
        protected const string LoginUrl = $"{BaseUrl}/Account/Login";
        protected const string RegisterUrl = $"{BaseUrl}/Account/Register";
        protected const string DefaultPassword = "TestPass123!";

        protected readonly IWebDriver Driver;
        protected string CurrentUsername { get; private set; } = string.Empty;

        private readonly List<string> _createdTestTitles = [];
        private readonly List<string> _createdAuthorUsernames = [];

        protected BaseUITest(bool autoLogin = true)
        {
            EnsureServerIsRunning();

            var options = new ChromeOptions();
            // options.AddArgument("--headless");

            Driver = new ChromeDriver(options);
            try
            {
                Driver.Manage().Timeouts().ImplicitWait = TimeSpan.FromSeconds(2);

                if (autoLogin)
                {
                    CurrentUsername = RegisterAndLoginViaUi();
                }
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        protected static string GetDbPath() =>
            Path.GetFullPath(Path.Combine(
                AppContext.BaseDirectory, "..", "..", "..", "..", "KPI_course_work", "quiz.db"));

        protected int SeedTestForCurrentAuthor(Test test)
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite($"Data Source={GetDbPath()}")
                .Options;

            using var db = new AppDbContext(options);
            var author = db.Authors.First(a => a.Username == CurrentUsername);

            test.AuthorId = author.Id;
            _createdTestTitles.Add(test.Title);

            db.Tests.Add(test);
            db.SaveChanges();

            return test.Id;
        }

        private static void EnsureServerIsRunning()
        {
            try
            {
                using var client = new TcpClient();
                if (!client.ConnectAsync("localhost", 5218).Wait(TimeSpan.FromSeconds(2)))
                {
                    throw new InvalidOperationException();
                }
            }
            catch
            {
                throw new InvalidOperationException(
                    $"Сервер не запущено на {BaseUrl}. Запусти KPI_course_work перед прогоном UI-тестів.");
            }
        }

        protected static bool IsTestsIndexUrl(string url)
        {
            var normalized = url.TrimEnd('/');
            return normalized.Equals(BaseUrl, StringComparison.OrdinalIgnoreCase)
                || normalized.EndsWith("/Tests", StringComparison.OrdinalIgnoreCase);
        }

        protected void ScrollToAndClick(IWebElement element)
        {
            var js = (IJavaScriptExecutor)Driver;
            js.ExecuteScript("arguments[0].scrollIntoView({ block: 'center', behavior: 'instant' });", element);

            var wait = new WebDriverWait(Driver, TimeSpan.FromSeconds(3));
            wait.Until(_ => Convert.ToBoolean(js.ExecuteScript(
                "var r = arguments[0].getBoundingClientRect(); return r.top >= 0 && r.bottom <= window.innerHeight + 1;",
                element)));

            element.Click();
        }

        protected string RegisterAndLoginViaUi(string? username = null, string password = DefaultPassword)
        {
            username ??= $"author_{Guid.NewGuid().ToString("N")[..8]}";
            _createdAuthorUsernames.Add(username);

            Driver.Navigate().GoToUrl(RegisterUrl);

            Driver.FindElement(By.Id("Username")).SendKeys(username);
            Driver.FindElement(By.Id("Password")).SendKeys(password);
            Driver.FindElement(By.Id("ConfirmPassword")).SendKeys(password);

            ScrollToAndClick(Driver.FindElement(By.Id("register-submit-btn")));

            var wait = new WebDriverWait(Driver, TimeSpan.FromSeconds(5));
            wait.Until(d => IsTestsIndexUrl(d.Url));

            CurrentUsername = username;
            return username;
        }

        protected void LoginViaUi(string username, string password = DefaultPassword)
        {
            Driver.Navigate().GoToUrl(LoginUrl);

            Driver.FindElement(By.Id("Username")).SendKeys(username);
            Driver.FindElement(By.Id("Password")).SendKeys(password);

            ScrollToAndClick(Driver.FindElement(By.Id("login-submit-btn")));

            var wait = new WebDriverWait(Driver, TimeSpan.FromSeconds(5));
            wait.Until(d => IsTestsIndexUrl(d.Url));

            CurrentUsername = username;
        }

        protected void LogoutViaUi()
        {
            ScrollToAndClick(Driver.FindElement(By.Id("logout-btn")));

            var wait = new WebDriverWait(Driver, TimeSpan.FromSeconds(5));
            wait.Until(d => d.Url.Contains("/Account/Login", StringComparison.OrdinalIgnoreCase));
        }

        protected void CreateTestViaUi(
            string title,
            string questionText = "Тестове питання?",
            string option1 = "Правильний варіант",
            string option2 = "Неправильний варіант",
            bool showAnswersAtEnd = false)
        {
            _createdTestTitles.Add(title);

            Driver.Navigate().GoToUrl(CreateUrl);

            Driver.FindElement(By.Id("Title")).SendKeys(title);
            var showAnswersCheckbox = Driver.FindElement(By.Id("ShowAnswersAtEnd"));
            if (showAnswersCheckbox.Selected != showAnswersAtEnd)
            {
                ScrollToAndClick(showAnswersCheckbox);
            }

            Driver.FindElement(By.XPath("//input[contains(@placeholder, 'Текст питання')]")).SendKeys(questionText);
            Driver.FindElement(By.XPath("(//input[contains(@class, 'correct-answer-cb')])[1]")).Click();

            var optionInputs = Driver.FindElements(By.XPath("//input[contains(@placeholder, 'Варіант відповіді')]"));
            optionInputs[0].SendKeys(option1);
            optionInputs[1].SendKeys(option2);

            var submitBtn = Driver.FindElement(By.CssSelector("button[type='submit']:not(#logout-btn)"));
            ScrollToAndClick(submitBtn);

            var wait = new WebDriverWait(Driver, TimeSpan.FromSeconds(5));
            wait.Until(d => IsTestsIndexUrl(d.Url));
        }

        private void CleanupCreatedData()
        {
            if (_createdAuthorUsernames.Count == 0 && _createdTestTitles.Count == 0) return;

            var dbPath = Path.GetFullPath(Path.Combine(
                AppContext.BaseDirectory, "..", "..", "..", "..", "KPI_course_work", "quiz.db"));

            if (!File.Exists(dbPath)) return;

            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite($"Data Source={dbPath}")
                .Options;

            using var db = new AppDbContext(options);

            // Каскадно видаляє авторів разом із їхніми тестами, питаннями та спробами студентів
            if (_createdAuthorUsernames.Count > 0)
            {
                var authorsToDelete = db.Authors
                    .Include(a => a.Tests)
                    .Where(a => _createdAuthorUsernames.Contains(a.Username))
                    .ToList();

                if (authorsToDelete.Count > 0)
                {
                    db.Authors.RemoveRange(authorsToDelete);
                }
            }

            if (_createdTestTitles.Count > 0)
            {
                var leftoverTests = db.Tests
                    .Where(t => _createdTestTitles.Contains(t.Title))
                    .ToList();

                if (leftoverTests.Count > 0)
                {
                    db.Tests.RemoveRange(leftoverTests);
                }
            }

            db.SaveChanges();
        }

        public void Dispose()
        {
            try
            {
                Driver.Quit();
                Driver.Dispose();
            }
            finally
            {
                CleanupCreatedData();
            }
        }
    }
}