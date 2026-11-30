using FluentAssertions;
using OpenQA.Selenium;
using OpenQA.Selenium.Interactions;
using OpenQA.Selenium.Support.UI;

namespace KPI_course_work.Tests.UI
{
    public class TestSharingUITests : BaseUITest
    {
        [Fact]
        public void ShareButton_CopiesValidQuizLinkToClipboard_AndShowsFeedback()
        {
            // Arrange
            Driver.Manage().Window.Maximize();
            string uniqueTitle = $"Share Test {Guid.NewGuid().ToString("N")[..6]}";
            CreateTestViaUi(uniqueTitle);

            var shareBtn = Driver.FindElement(By.CssSelector($".share-test-btn[data-test-title='{uniqueTitle}']"));
            string expectedUrl = shareBtn.GetAttribute("data-share-url")!;

            // Act
            ScrollToAndClick(shareBtn);

            var wait = new WebDriverWait(Driver, TimeSpan.FromSeconds(5));
            wait.Until(_ => shareBtn.Text.Trim() == "Скопійовано!");

            string buttonClassAfterClick = shareBtn.GetAttribute("class")!;
            var alertBox = Driver.FindElement(By.Id("share-status-alert"));
            bool alertDisplayed = alertBox.Displayed;
            string alertText = alertBox.Text;

            // Перевіряємо системний буфер обміну через вставку в поле вводу
            Driver.Navigate().GoToUrl(CreateUrl);
            var titleInput = Driver.FindElement(By.Id("Title"));

            new Actions(Driver)
                .Click(titleInput)
                .KeyDown(Keys.Control)
                .SendKeys("v")
                .KeyUp(Keys.Control)
                .Perform();

            // Assert
            expectedUrl.Should().MatchRegex(@"^http://localhost:5218/Quiz/Take/\d+$");
            buttonClassAfterClick.Should().Contain("btn-success");
            alertDisplayed.Should().BeTrue();
            alertText.Should().Contain(expectedUrl);
            titleInput.GetAttribute("value").Should().Be(expectedUrl);
        }
    }
}