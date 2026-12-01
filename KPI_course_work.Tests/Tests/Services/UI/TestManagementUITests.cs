using FluentAssertions;
using OpenQA.Selenium;

namespace KPI_course_work.Tests.UI
{
    public class TestManagementUITests : BaseUITest
    {
        private IAlert WaitForAlert(int seconds = 5)
        {
            return Wait(seconds).Until(d =>
            {
                try
                {
                    return d.SwitchTo().Alert();
                }
                catch (NoAlertPresentException)
                {
                    return null!;
                }
            });
        }

        [Fact]
        public void EditTest_UpdatesTitleAndAddsSecondQuestion_PersistsChanges()
        {
            // Arrange
            var oldTitle = UniqueName("EditOld");
            var newTitle = UniqueName("EditNew");
            var testId = SeedSimpleSingleChoiceTest(oldTitle, questionText: "Початкове питання");

            Driver.Navigate().GoToUrl(TestsIndexUrl);

            // Act: відкриваємо редагування, оновлюємо поля та динамічно додаємо друге питання
            ScrollToAndClick(Driver.FindElement(By.CssSelector($"a.edit-test-btn[data-test-title='{oldTitle}']")));
            Wait().Until(d => d.Url.Contains($"/Tests/Edit/{testId}", StringComparison.OrdinalIgnoreCase));

            var titleInput = Driver.FindElement(By.Id("Title"));
            titleInput.GetAttribute("value").Should().Be(oldTitle);
            titleInput.Clear();
            titleInput.SendKeys(newTitle);

            var firstQuestionInput = Driver.FindElement(By.XPath("//input[contains(@placeholder, 'Текст питання')]"));
            firstQuestionInput.Clear();
            firstQuestionInput.SendKeys("Оновлене перше питання");

            ScrollToAndClick(Driver.FindElement(By.Id("add-question-btn")));

            var cards = Driver.FindElements(By.CssSelector(".question-card"));
            cards.Should().HaveCount(2);

            var secondCard = cards[1];
            secondCard.FindElement(By.XPath(".//input[contains(@placeholder, 'Текст питання')]"))
                .SendKeys("Додане друге питання");
            secondCard.FindElement(By.CssSelector(".correct-answer-cb")).Click();

            var secondOptions = secondCard.FindElements(By.XPath(".//input[contains(@placeholder, 'Варіант відповіді')]"));
            secondOptions[0].SendKeys("Так");
            secondOptions[1].SendKeys("Ні");

            ScrollToAndClick(Driver.FindElement(By.CssSelector("button[type='submit']:not(#logout-btn)")));
            Wait().Until(d => IsTestsIndexUrl(d.Url));

            // Assert: нова назва в таблиці й обидва питання доступні на сторінці проходження
            Driver.PageSource.Should().Contain(newTitle);
            Driver.PageSource.Should().NotContain(oldTitle);

            Driver.Navigate().GoToUrl($"{BaseUrl}/Quiz/Take/{testId}");
            Driver.FindElements(By.CssSelector(".quiz-question-card")).Should().HaveCount(2);
            Driver.PageSource.Should().Contain("Оновлене перше питання");
            Driver.PageSource.Should().Contain("Додане друге питання");
        }

        [Fact]
        public void DeleteTest_ConfirmAlert_RemovesFromTableAndDisablesQuizLink()
        {
            // Arrange
            var testTitle = UniqueName("DeleteYes");
            var testId = SeedSimpleSingleChoiceTest(testTitle, questionText: "Питання на видалення");

            Driver.Navigate().GoToUrl(TestsIndexUrl);

            // Act: натискаємо «Видалити» і підтверджуємо діалог
            ScrollToAndClick(Driver.FindElement(By.CssSelector($"button.delete-test-btn[data-test-title='{testTitle}']")));
            WaitForAlert().Accept();

            Wait().Until(d => d.FindElements(By.CssSelector($"button.delete-test-btn[data-test-title='{testTitle}']")).Count == 0);

            // Assert: тест зник із таблиці, а його публічне посилання більше не відкриває форму (404)
            Driver.PageSource.Should().NotContain(testTitle);

            Driver.Navigate().GoToUrl($"{BaseUrl}/Quiz/Take/{testId}");
            Driver.FindElements(By.Id("quiz-form")).Should().BeEmpty();
        }

        [Fact]
        public void DeleteTest_DismissAlert_KeepsTestInTable()
        {
            // Arrange
            var testTitle = UniqueName("DeleteNo");
            SeedSimpleSingleChoiceTest(testTitle, questionText: "Залишити тест");

            Driver.Navigate().GoToUrl(TestsIndexUrl);

            // Act: натискаємо «Видалити» і скасовуємо діалог
            ScrollToAndClick(Driver.FindElement(By.CssSelector($"button.delete-test-btn[data-test-title='{testTitle}']")));
            WaitForAlert().Dismiss();

            // Assert: тест залишився в таблиці
            Driver.FindElements(By.CssSelector($"button.delete-test-btn[data-test-title='{testTitle}']"))
                .Should().ContainSingle();
        }
    }
}