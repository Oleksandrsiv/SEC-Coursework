using FluentAssertions;
using OpenQA.Selenium;

namespace KPI_course_work.Tests.UI
{
    public class AuthAndIsolationUITests : BaseUITest
    {
        public AuthAndIsolationUITests() : base(autoLogin: false) { }

        [Theory]
        [InlineData(TestsIndexUrl)]
        [InlineData(CreateUrl)]
        public void AnonymousUser_AccessingProtectedRoute_IsRedirectedToLogin(string protectedUrl)
        {
            // Arrange: анонімний користувач без cookie-авторизації

            // Act
            Driver.Navigate().GoToUrl(protectedUrl);
            Wait().Until(d => d.Url.Contains("/Account/Login", StringComparison.OrdinalIgnoreCase));

            // Assert
            Driver.Url.Should().Contain("/Account/Login");
        }

        [Fact]
        public void TwoAuthors_CannotSeeEachOthersTests_OrOpenForeignResults()
        {
            // Arrange: Автор 1 реєструється, створює приватний тест і виходить
            RegisterAndLoginViaUi();
            var privateTestTitle = UniqueName("PrivateTest");
            CreateTestViaUi(privateTestTitle);

            var foreignResultsUrl = Driver.FindElement(
                By.CssSelector($"a.results-test-btn[data-test-title='{privateTestTitle}']"))
                .GetAttribute("href");

            LogoutViaUi();

            // Act: Автор 2 реєструється та намагається відкрити чужий журнал за прямим URL
            RegisterAndLoginViaUi();
            var author2IndexPage = Driver.PageSource;

            Driver.Navigate().GoToUrl(foreignResultsUrl!);

            // Assert: чужого тесту немає в таблиці, а прямий перехід повертає 404 без таблиці спроб
            author2IndexPage.Should().NotContain(privateTestTitle);
            Driver.FindElements(By.Id("attempts-table")).Should().BeEmpty();
            Driver.PageSource.Should().NotContain(privateTestTitle);
        }

        [Fact]
        public void Login_InvalidPassword_ShowsErrorAndStaysOnLoginPage()
        {
            // Arrange
            var username = RegisterAndLoginViaUi();
            LogoutViaUi();

            // Act
            SubmitLoginForm(username, "WrongPass999!");
            Wait().Until(d => d.PageSource.Contains("Невірний логін або пароль."));

            // Assert
            Driver.Url.Should().Contain("/Account/Login");
            Driver.PageSource.Should().Contain("Невірний логін або пароль.");
        }

        [Fact]
        public void Register_DuplicateUsername_ShowsErrorAndDoesNotLogin()
        {
            // Arrange
            var existingUsername = RegisterAndLoginViaUi();
            LogoutViaUi();

            // Act
            SubmitRegisterForm(existingUsername, DefaultPassword);
            Wait().Until(d => d.PageSource.Contains("Такий логін уже зайнятий."));

            // Assert
            Driver.Url.Should().Contain("/Account/Register");
            Driver.PageSource.Should().Contain("Такий логін уже зайнятий.");
        }

        [Fact]
        public void Register_PasswordMismatch_ShowsValidationError()
        {
            // Arrange
            var username = UniqueName("mismatch");

            // Act
            SubmitRegisterForm(username, "Secret123!", "Different456!");
            Wait().Until(d => d.FindElement(By.CssSelector("span[data-valmsg-for='ConfirmPassword']"))
                .Text.Contains("Паролі не співпадають"));

            // Assert
            Driver.Url.Should().Contain("/Account/Register");
        }
    }
}