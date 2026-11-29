using FluentAssertions;
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Support.UI;
using System;
using System.Drawing;
using System.Linq;
using Xunit;

namespace KPI_course_work.Tests.UI
{
    public class TestCreationUITests : IDisposable
    {
        private readonly IWebDriver _driver;
        private readonly string _baseUrl = "http://localhost:5218/Tests/Create";

        public TestCreationUITests()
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

        // 1. Мобільний вигляд + чесна серверна валідація (TestValidator) + збереження введених даних
        [Fact]
        public void CreateTest_MobileView_NoCorrectAnswer_ShowsServerErrorAndPreservesInput()
        {
            _driver.Manage().Window.Size = new Size(390, 700);
            _driver.Navigate().GoToUrl(_baseUrl);

            const string enteredTitle = "Мобільний тест без відповіді";
            const string enteredQuestion = "Питання без жодної галочки?";

            _driver.FindElement(By.Id("Title")).SendKeys(enteredTitle);
            _driver.FindElement(By.XPath("//input[contains(@placeholder, 'Текст питання')]")).SendKeys(enteredQuestion);

            var optionInputs = _driver.FindElements(By.XPath("//input[contains(@placeholder, 'Варіант відповіді')]"));
            optionInputs[0].SendKeys("Варіант А");
            optionInputs[1].SendKeys("Варіант Б");

            var submitBtn = _driver.FindElement(By.XPath("//button[contains(text(), 'Зберегти тест')]"));
            ScrollToAndClick(submitBtn);

            var wait = new WebDriverWait(_driver, TimeSpan.FromSeconds(5));
            var errorText = wait.Until(d =>
            {
                var items = d.FindElements(By.CssSelector(".validation-summary-errors li"));
                var combined = string.Join(" ", items.Select(i => i.Text).Where(t => !string.IsNullOrWhiteSpace(t)));
                return string.IsNullOrWhiteSpace(combined) ? null : combined;
            });

            _driver.Url.Should().Contain("/Tests/Create");
            errorText.Should().NotBeNullOrWhiteSpace();

            _driver.FindElement(By.Id("Title")).GetAttribute("value").Should().Be(enteredTitle);
            _driver.FindElement(By.XPath("//input[contains(@placeholder, 'Текст питання')]"))
                .GetAttribute("value").Should().Be(enteredQuestion);
        }

        // 2. Тестування динамічної взаємодії (JavaScript без перезавантаження)
        [Fact]
        public void CreateTest_AddQuestionButton_DynamicallyAddsNewQuestionCard()
        {
            _driver.Manage().Window.Maximize();
            _driver.Navigate().GoToUrl(_baseUrl);

            var initialCards = _driver.FindElements(By.XPath("//div[contains(@class, 'question-card')]"));
            initialCards.Should().HaveCount(1);

            var addQuestionBtn = _driver.FindElement(By.XPath("//button[contains(text(), '+ Додати питання')]"));
            ScrollToAndClick(addQuestionBtn);

            var updatedCards = _driver.FindElements(By.XPath("//div[contains(@class, 'question-card')]"));
            updatedCards.Should().HaveCount(2);
        }

        // 3. Повний Happy Path з унікальною назвою тесту (захист від хибного проходження на старих записах БД)
        [Fact]
        public void CreateTest_ValidData_FillsFormAndRedirects()
        {
            _driver.Manage().Window.Maximize();
            _driver.Navigate().GoToUrl(_baseUrl);

            string uniqueSuffix = Guid.NewGuid().ToString("N")[..8];
            string expectedTitle = $"Selenium Test {uniqueSuffix}";

            _driver.FindElement(By.Id("Title")).SendKeys(expectedTitle);
            _driver.FindElement(By.Id("ShowAnswersAtEnd")).Click();

            var qInput = _driver.FindElement(By.XPath("//input[contains(@placeholder, 'Текст питання')]"));
            qInput.SendKeys("Який фреймворк ми використовуємо для UI тестів?");

            var firstOptionCb = _driver.FindElement(By.XPath("(//input[contains(@class, 'correct-answer-cb')])[1]"));
            firstOptionCb.Click();

            var optionInputs = _driver.FindElements(By.XPath("//input[contains(@placeholder, 'Варіант відповіді')]"));
            optionInputs[0].SendKeys("Selenium WebDriver");
            optionInputs[1].SendKeys("Щось інше");

            var submitBtn = _driver.FindElement(By.XPath("//button[@type='submit']"));
            ScrollToAndClick(submitBtn);

            var wait = new WebDriverWait(_driver, TimeSpan.FromSeconds(5));
            wait.Until(d => !d.Url.Contains("/Tests/Create"));

            _driver.Url.Should().EndWith("/Tests");

            var bodyText = _driver.FindElement(By.TagName("body")).Text;
            bodyText.Should().Contain(expectedTitle);
        }

        // 4. Кастомний JS для чекбоксів (Single Choice має залишати лише одну галочку)
        [Fact]
        public void CreateTest_SingleChoice_ChangesCheckboxSelectionDynamically()
        {
            _driver.Manage().Window.Maximize();
            _driver.Navigate().GoToUrl(_baseUrl);

            var checkboxes = _driver.FindElements(By.XPath("//input[contains(@class, 'correct-answer-cb')]"));

            checkboxes[0].Click();
            checkboxes[0].Selected.Should().BeTrue();

            checkboxes[1].Click();
            checkboxes[1].Selected.Should().BeTrue();
            checkboxes[0].Selected.Should().BeFalse();
        }

        // 5. Навігація: кнопка «Скасувати» повертає до списку тестів
        [Fact]
        public void CreateTest_CancelButton_RedirectsToIndex()
        {
            _driver.Manage().Window.Maximize();
            _driver.Navigate().GoToUrl(_baseUrl);

            var cancelBtn = _driver.FindElement(By.XPath("//a[contains(text(), 'Скасувати')]"));
            ScrollToAndClick(cancelBtn);

            _driver.Url.Should().EndWith("/Tests");
        }

        public void Dispose()
        {
            _driver.Quit();
            _driver.Dispose();
        }
    }
}