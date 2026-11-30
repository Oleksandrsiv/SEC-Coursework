using FluentAssertions;
using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;

namespace KPI_course_work.Tests.UI
{
    public class AuthAndIsolationUITests : BaseUITest
    {
        public AuthAndIsolationUITests() : base(autoLogin: false) { }

        [Fact]
        public void AnonymousUser_AccessingProtectedRoutes_IsRedirectedToLogin()
        {
            var wait = new WebDriverWait(Driver, TimeSpan.FromSeconds(5));

            Driver.Navigate().GoToUrl(TestsIndexUrl);
            wait.Until(d => d.Url.Contains("/Account/Login", StringComparison.OrdinalIgnoreCase));
            Driver.Url.Should().Contain("/Account/Login");

            Driver.Navigate().GoToUrl(CreateUrl);
            wait.Until(d => d.Url.Contains("/Account/Login", StringComparison.OrdinalIgnoreCase));
            Driver.Url.Should().Contain("/Account/Login");
        }

        [Fact]
        public void TwoAuthors_CannotSeeEachOthersTests_OrOpenForeignResults()
        {
            // Arrange: Автор 1 реєструється і створює приватний тест
            RegisterAndLoginViaUi();
            var privateTestTitle = $"Private Test {Guid.NewGuid().ToString("N")[..6]}";
            CreateTestViaUi(privateTestTitle);

            var foreignResultsUrl = Driver.FindElement(
                By.CssSelector($"a.results-test-btn[data-test-title='{privateTestTitle}']"))
                .GetAttribute("href");

            LogoutViaUi();

            // Act: Автор 2 реєструється у своєму кабінеті
            RegisterAndLoginViaUi();

            // Assert: чужого тесту немає в таблиці Автора 2
            Driver.PageSource.Should().NotContain(privateTestTitle);

            // Assert: прямий перехід за чужим URL журналу не відкриває результати (404)
            Driver.Navigate().GoToUrl(foreignResultsUrl!);
            Driver.FindElements(By.Id("attempts-table")).Should().BeEmpty();
            Driver.PageSource.Should().NotContain(privateTestTitle);
        }

        [Fact]
        public void Login_InvalidPassword_ShowsErrorAndStaysOnLoginPage()
        {
            var username = RegisterAndLoginViaUi();
            LogoutViaUi();

            Driver.Navigate().GoToUrl(LoginUrl);
            Driver.FindElement(By.Id("Username")).SendKeys(username);
            Driver.FindElement(By.Id("Password")).SendKeys("WrongPass999!");
            ScrollToAndClick(Driver.FindElement(By.Id("login-submit-btn")));

            var wait = new WebDriverWait(Driver, TimeSpan.FromSeconds(5));
            wait.Until(d => d.PageSource.Contains("Невірний логін або пароль."));

            Driver.Url.Should().Contain("/Account/Login");
            Driver.PageSource.Should().Contain("Невірний логін або пароль.");
        }

        [Fact]
        public void Register_DuplicateUsername_ShowsErrorAndDoesNotLogin()
        {
            var existingUsername = RegisterAndLoginViaUi();
            LogoutViaUi();

            Driver.Navigate().GoToUrl(RegisterUrl);
            Driver.FindElement(By.Id("Username")).SendKeys(existingUsername);
            Driver.FindElement(By.Id("Password")).SendKeys(DefaultPassword);
            Driver.FindElement(By.Id("ConfirmPassword")).SendKeys(DefaultPassword);
            ScrollToAndClick(Driver.FindElement(By.Id("register-submit-btn")));

            var wait = new WebDriverWait(Driver, TimeSpan.FromSeconds(5));
            wait.Until(d => d.PageSource.Contains("Такий логін уже зайнятий."));

            Driver.Url.Should().Contain("/Account/Register");
            Driver.PageSource.Should().Contain("Такий логін уже зайнятий.");
        }

        [Fact]
        public void Register_PasswordMismatch_ShowsValidationError()
        {
            Driver.Navigate().GoToUrl(RegisterUrl);
            Driver.FindElement(By.Id("Username")).SendKeys($"mismatch_{Guid.NewGuid().ToString("N")[..6]}");
            Driver.FindElement(By.Id("Password")).SendKeys("Secret123!");
            Driver.FindElement(By.Id("ConfirmPassword")).SendKeys("Different456!");
            ScrollToAndClick(Driver.FindElement(By.Id("register-submit-btn")));

            var wait = new WebDriverWait(Driver, TimeSpan.FromSeconds(5));
            wait.Until(d => d.FindElement(By.CssSelector("span[data-valmsg-for='ConfirmPassword']"))
                .Text.Contains("Паролі не співпадають"));

            Driver.Url.Should().Contain("/Account/Register");
        }
    }
}