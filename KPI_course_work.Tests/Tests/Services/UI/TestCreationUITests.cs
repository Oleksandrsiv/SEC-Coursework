using FluentAssertions;
using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;
using System.Drawing;

namespace KPI_course_work.Tests.UI
{
    public class TestCreationUITests : BaseUITest
    {
        [Fact]
        public void CreateTest_MobileView_NoCorrectAnswer_ShowsServerErrorAndPreservesInput()
        {
            // Arrange
            Driver.Manage().Window.Size = new Size(390, 700);
            Driver.Navigate().GoToUrl(CreateUrl);

            const string enteredTitle = "Мобільний тест без відповіді";
            const string enteredQuestion = "Питання без жодної галочки?";

            Driver.FindElement(By.Id("Title")).SendKeys(enteredTitle);
            Driver.FindElement(By.XPath("//input[contains(@placeholder, 'Текст питання')]")).SendKeys(enteredQuestion);

            var optionInputs = Driver.FindElements(By.XPath("//input[contains(@placeholder, 'Варіант відповіді')]"));
            optionInputs[0].SendKeys("Варіант А");
            optionInputs[1].SendKeys("Варіант Б");

            var submitBtn = Driver.FindElement(By.XPath("//button[contains(text(), 'Зберегти тест')]"));

            // Act
            ScrollToAndClick(submitBtn);

            var wait = new WebDriverWait(Driver, TimeSpan.FromSeconds(5));
            var errorText = wait.Until(d =>
            {
                var items = d.FindElements(By.CssSelector(".validation-summary-errors li"));
                var combined = string.Join(" ", items.Select(i => i.Text).Where(t => !string.IsNullOrWhiteSpace(t)));
                return string.IsNullOrWhiteSpace(combined) ? null : combined;
            });

            // Assert
            Driver.Url.Should().Contain("/Tests/Create");
            errorText.Should().NotBeNullOrWhiteSpace();
            Driver.FindElement(By.Id("Title")).GetAttribute("value").Should().Be(enteredTitle);
            Driver.FindElement(By.XPath("//input[contains(@placeholder, 'Текст питання')]"))
                .GetAttribute("value").Should().Be(enteredQuestion);
        }

        [Fact]
        public void CreateTest_AddQuestionButton_DynamicallyAddsNewQuestionCard()
        {
            // Arrange
            Driver.Manage().Window.Maximize();
            Driver.Navigate().GoToUrl(CreateUrl);

            var initialCards = Driver.FindElements(By.XPath("//div[contains(@class, 'question-card')]"));
            initialCards.Should().HaveCount(1);

            var addQuestionBtn = Driver.FindElement(By.XPath("//button[contains(text(), '+ Додати питання')]"));

            // Act
            ScrollToAndClick(addQuestionBtn);

            // Assert
            var updatedCards = Driver.FindElements(By.XPath("//div[contains(@class, 'question-card')]"));
            updatedCards.Should().HaveCount(2);
        }

        [Fact]
        public void CreateTest_ValidData_FillsFormAndRedirects()
        {
            // Arrange
            Driver.Manage().Window.Maximize();
            string expectedTitle = $"Selenium Test {Guid.NewGuid().ToString("N")[..8]}";

            // Act
            CreateTestViaUi(
                title: expectedTitle,
                questionText: "Який фреймворк ми використовуємо для UI тестів?",
                option1: "Selenium WebDriver",
                option2: "Щось інше",
                showAnswersAtEnd: true);

            // Assert
            IsTestsIndexUrl(Driver.Url).Should().BeTrue($"actual URL was {Driver.Url}");
            Driver.FindElement(By.TagName("body")).Text.Should().Contain(expectedTitle);
        }

        [Fact]
        public void CreateTest_SingleChoice_ChangesCheckboxSelectionDynamically()
        {
            // Arrange
            Driver.Manage().Window.Maximize();
            Driver.Navigate().GoToUrl(CreateUrl);

            var checkboxes = Driver.FindElements(By.XPath("//input[contains(@class, 'correct-answer-cb')]"));
            checkboxes[0].Click();

            // Act
            checkboxes[1].Click();

            // Assert
            checkboxes[1].Selected.Should().BeTrue();
            checkboxes[0].Selected.Should().BeFalse();
        }

        [Fact]
        public void CreateTest_CancelButton_RedirectsToIndex()
        {
            // Arrange
            Driver.Manage().Window.Maximize();
            Driver.Navigate().GoToUrl(CreateUrl);

            var cancelBtn = Driver.FindElement(By.XPath("//a[contains(text(), 'Скасувати')]"));

            // Act
            ScrollToAndClick(cancelBtn);

            // Assert
            IsTestsIndexUrl(Driver.Url).Should().BeTrue($"actual URL was {Driver.Url}");
        }
    }
}