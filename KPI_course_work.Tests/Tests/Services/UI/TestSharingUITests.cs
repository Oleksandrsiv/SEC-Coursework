using FluentAssertions;
using OpenQA.Selenium;
using OpenQA.Selenium.Interactions;

namespace KPI_course_work.Tests.UI
{
    public class TestSharingUITests : BaseUITest
    {
        [Fact]
        public void ShareButton_CopiesValidQuizLinkToClipboard_AndShowsFeedback()
        {
            // Arrange
            Driver.Manage().Window.Maximize();
            var uniqueTitle = UniqueName("ShareTest");
            CreateTestViaUi(uniqueTitle);

            var shareBtn = Driver.FindElement(By.CssSelector($".share-test-btn[data-test-title='{uniqueTitle}']"));
            string expectedUrl = shareBtn.GetAttribute("data-share-url")!;

            // Act: копіюємо посилання й перевіряємо вміст системного буфера через вставку Ctrl+V
            ScrollToAndClick(shareBtn);
            Wait().Until(_ => shareBtn.Text.Trim() == "Скопійовано!");

            string buttonClassAfterClick = shareBtn.GetAttribute("class")!;
            var alertBox = Driver.FindElement(By.Id("share-status-alert"));
            bool alertDisplayed = alertBox.Displayed;
            string alertText = alertBox.Text;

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