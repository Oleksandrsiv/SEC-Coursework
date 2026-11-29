using FluentAssertions;
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Interactions;
using OpenQA.Selenium.Support.UI;
using System;
using System.Drawing;
using Xunit;

namespace KPI_course_work.Tests.UI
{
    public class TestSharingUITests : IDisposable
    {
        private readonly IWebDriver _driver;
        private readonly string _createUrl = "http://localhost:5218/Tests/Create";

        public TestSharingUITests()
        {
            var options = new ChromeOptions();
            // options.AddArgument("--headless");

            _driver = new ChromeDriver(options);
            _driver.Manage().Timeouts().ImplicitWait = TimeSpan.FromSeconds(2);
        }

        private void ScrollToAndClick(IWebElement element)
        {
            var js = (IJavaScriptExecutor)_driver;
            js.ExecuteScript("arguments[0].scrollIntoView({ block: 'center', behavior: 'instant' });", element);

            var wait = new WebDriverWait(_driver, TimeSpan.FromSeconds(3));
            wait.Until(_ => Convert.ToBoolean(js.ExecuteScript(
                "var r = arguments[0].getBoundingClientRect(); return r.top >= 0 && r.bottom <= window.innerHeight + 1;",
                element)));

            element.Click();
        }

        [Fact]
        public void ShareButton_CopiesValidQuizLinkToClipboard_AndShowsFeedback()
        {
            _driver.Manage().Window.Maximize();
            _driver.Navigate().GoToUrl(_createUrl);

            // 1. Створюємо тест, щоб гарантувати наявність запису навіть на порожній БД
            string uniqueTitle = $"Share Test {Guid.NewGuid().ToString("N")[..6]}";
            _driver.FindElement(By.Id("Title")).SendKeys(uniqueTitle);
            _driver.FindElement(By.XPath("//input[contains(@placeholder, 'Текст питання')]"))
                .SendKeys("Питання для перевірки посилання?");
            _driver.FindElement(By.XPath("(//input[contains(@class, 'correct-answer-cb')])[1]")).Click();

            var optionInputs = _driver.FindElements(By.XPath("//input[contains(@placeholder, 'Варіант відповіді')]"));
            optionInputs[0].SendKeys("Так");
            optionInputs[1].SendKeys("Ні");

            var submitBtn = _driver.FindElement(By.XPath("//button[@type='submit']"));
            ScrollToAndClick(submitBtn);

            var wait = new WebDriverWait(_driver, TimeSpan.FromSeconds(5));
            wait.Until(d => d.Url.EndsWith("/Tests"));

            // 2. Знаходимо кнопку «Поділитися» саме для щойно створеного тесту й клікаємо
            var shareBtn = _driver.FindElement(
                By.CssSelector($".share-test-btn[data-test-title='{uniqueTitle}']"));
            string expectedUrl = shareBtn.GetAttribute("data-share-url")!;

            expectedUrl.Should().MatchRegex(@"^http://localhost:5218/Quiz/Take/\d+$");

            ScrollToAndClick(shareBtn);

            // 3. Перевіряємо візуальний відгук на кнопці та у банері сповіщення
            wait.Until(_ => shareBtn.Text.Trim() == "Скопійовано!");
            shareBtn.GetAttribute("class").Should().Contain("btn-success");

            var alertBox = _driver.FindElement(By.Id("share-status-alert"));
            alertBox.Displayed.Should().BeTrue();
            alertBox.Text.Should().Contain(expectedUrl);

            // 4. Чесна перевірка реального буфера обміну через Ctrl+V
            _driver.Navigate().GoToUrl(_createUrl);
            var titleInput = _driver.FindElement(By.Id("Title"));

            new Actions(_driver)
                .Click(titleInput)
                .KeyDown(Keys.Control)
                .SendKeys("v")
                .KeyUp(Keys.Control)
                .Perform();

            titleInput.GetAttribute("value").Should().Be(expectedUrl);
        }

        public void Dispose()
        {
            _driver.Quit();
            _driver.Dispose();
        }
    }
}