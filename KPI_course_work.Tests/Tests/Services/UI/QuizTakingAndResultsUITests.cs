using FluentAssertions;
using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;
using KPI_course_work.Models;

namespace KPI_course_work.Tests.UI
{
    public class QuizTakingAndResultsUITests : BaseUITest
    {
        [Fact]
        public void FullCycle_AnonymousStudentPassesQuiz_ShowsReview_AndSavesToTeacherResults()
        {
            // Arrange: учитель створює тест із показом відповідей у кінці
            var testTitle = $"Quiz Pass {Guid.NewGuid().ToString("N")[..6]}";
            var studentName = "Олександр Сіверин, КП-41";

            CreateTestViaUi(
                title: testTitle,
                questionText: "Столиця України?",
                option1: "Київ",
                option2: "Львів",
                showAnswersAtEnd: true);

            // Перевіряємо початковий лічильник результатів (0) та беремо посилання для студента
            var resultsBtnBefore = Driver.FindElement(
                By.CssSelector($"a.results-test-btn[data-test-title='{testTitle}']"));
            resultsBtnBefore.Text.Should().Contain("Результати (0)");

            var shareBtn = Driver.FindElement(
                By.CssSelector($"button.share-test-btn[data-test-title='{testTitle}']"));
            var quizUrl = shareBtn.GetAttribute("data-share-url");
            quizUrl.Should().Contain("/Quiz/Take/");

            LogoutViaUi();

            // Act: студент відкриває посилання напряму без авторизації та проходить тест
            Driver.Navigate().GoToUrl(quizUrl!);
            Driver.Url.Should().Contain("/Quiz/Take/");

            Driver.FindElement(By.Id("student-name")).SendKeys(studentName);
            ScrollToAndClick(Driver.FindElement(By.XPath("//label[contains(., 'Київ')]")));
            ScrollToAndClick(Driver.FindElement(By.Id("submit-quiz-btn")));

            var wait = new WebDriverWait(Driver, TimeSpan.FromSeconds(5));
            wait.Until(d => d.FindElements(By.Id("result-status")).Count > 0);

            // Assert (екран студента)
            Driver.FindElement(By.Id("result-student-name")).Text.Should().Be(studentName);
            Driver.FindElement(By.Id("result-status")).Text.Should().Contain("Складено");
            Driver.FindElement(By.Id("result-score")).Text.Should().Contain("1 / 1");
            Driver.FindElement(By.Id("result-percentage")).Text.Should().Contain("100%");
            Driver.FindElement(By.Id("answers-review-section")).Displayed.Should().BeTrue();
            Driver.FindElements(By.Id("answers-hidden-notice")).Should().BeEmpty();

            // Assert (журнал учителя)
            LoginViaUi(CurrentUsername);

            var resultsBtnAfter = Driver.FindElement(
                By.CssSelector($"a.results-test-btn[data-test-title='{testTitle}']"));
            resultsBtnAfter.Text.Should().Contain("Результати (1)");
            ScrollToAndClick(resultsBtnAfter);

            wait.Until(d => d.Url.Contains("/Tests/Results/", StringComparison.OrdinalIgnoreCase));

            Driver.FindElement(By.Id("stats-total-attempts")).Text.Should().Be("1");
            Driver.FindElement(By.Id("stats-passed-count")).Text.Should().Be("1");
            Driver.FindElement(By.Id("stats-average-percentage")).Text.Should().Contain("100%");

            var tableText = Driver.FindElement(By.Id("attempts-table")).Text;
            tableText.Should().Contain(studentName);
            tableText.Should().Contain("Складено");
        }

        [Fact]
        public void TakeButton_WrongAnswerWithHiddenReview_ShowsFailed_AndUpdatesResultsJournal()
        {
            // Arrange: тест із вимкненим показом правильних відповідей
            var testTitle = $"Quiz Fail {Guid.NewGuid().ToString("N")[..6]}";
            var studentName = "Студент Тестовий";

            CreateTestViaUi(
                title: testTitle,
                questionText: "2 + 2 = ?",
                option1: "4",
                option2: "5",
                showAnswersAtEnd: false);

            // Act: переходимо через кнопку «Пройти» у відповідному рядку таблиці
            var takeBtn = Driver.FindElement(
                By.XPath($"//tr[td[contains(text(), '{testTitle}')]]//a[contains(text(), 'Пройти')]"));
            ScrollToAndClick(takeBtn);

            var wait = new WebDriverWait(Driver, TimeSpan.FromSeconds(5));
            wait.Until(d => d.Url.Contains("/Quiz/Take/", StringComparison.OrdinalIgnoreCase));

            Driver.FindElement(By.Id("student-name")).SendKeys(studentName);
            ScrollToAndClick(Driver.FindElement(By.XPath("//label[contains(., '5')]")));
            ScrollToAndClick(Driver.FindElement(By.Id("submit-quiz-btn")));

            wait.Until(d => d.FindElements(By.Id("result-status")).Count > 0);

            // Assert (результат студента)
            Driver.FindElement(By.Id("result-status")).Text.Should().Contain("Не складено");
            Driver.FindElement(By.Id("result-score")).Text.Should().Contain("0 / 1");
            Driver.FindElement(By.Id("result-percentage")).Text.Should().Contain("0%");
            Driver.FindElement(By.Id("answers-hidden-notice")).Displayed.Should().BeTrue();
            Driver.FindElements(By.Id("answers-review-section")).Should().BeEmpty();

            // Assert (журнал учителя)
            Driver.Navigate().GoToUrl(TestsIndexUrl);
            var resultsBtn = Driver.FindElement(
                By.CssSelector($"a.results-test-btn[data-test-title='{testTitle}']"));
            resultsBtn.Text.Should().Contain("Результати (1)");
            ScrollToAndClick(resultsBtn);

            wait.Until(d => d.Url.Contains("/Tests/Results/", StringComparison.OrdinalIgnoreCase));

            Driver.FindElement(By.Id("stats-total-attempts")).Text.Should().Be("1");
            Driver.FindElement(By.Id("stats-passed-count")).Text.Should().Be("0");
            Driver.FindElement(By.Id("stats-average-percentage")).Text.Should().Contain("0%");
            Driver.FindElement(By.Id("attempts-table")).Text.Should().Contain("Не складено");
        }
        
        [Fact]
        public void MultipleChoiceAndMultipleAttempts_CalculatesAverageAndShowsSkippedBadge()
        {
            // Arrange: тест із Multiple Choice (2 бали) та Single Choice (2 бали)
            var testTitle = $"MultiAvg {Guid.NewGuid().ToString("N")[..6]}";
            var testId = SeedTestForCurrentAuthor(new Test
            {
                Title = testTitle,
                ShowAnswersAtEnd = true,
                Questions =
                [
                    new Question
                    {
                        Text = "Оберіть парні числа",
                        Type = QuestionType.MultipleChoice,
                        Points = 2,
                        AnswerOptions =
                        [
                            new AnswerOption { Text = "Число 2", IsCorrect = true },
                            new AnswerOption { Text = "Число 4", IsCorrect = true },
                            new AnswerOption { Text = "Число 5", IsCorrect = false }
                        ]
                    },
                    new Question
                    {
                        Text = "Основна мова .NET?",
                        Type = QuestionType.SingleChoice,
                        Points = 2,
                        AnswerOptions =
                        [
                            new AnswerOption { Text = "C#", IsCorrect = true },
                            new AnswerOption { Text = "PHP", IsCorrect = false }
                        ]
                    }
                ]
            });

            var quizUrl = $"{BaseUrl}/Quiz/Take/{testId}";
            var wait = new WebDriverWait(Driver, TimeSpan.FromSeconds(5));

            // Виходимо з кабінету вчителя — обидва студенти проходять анонімно
            LogoutViaUi();

            // Act 1: Студент 1 обирає обидва чекбокси + правильний radio -> 100%
            Driver.Navigate().GoToUrl(quizUrl);
            Driver.FindElement(By.Id("student-name")).SendKeys("Іван Відмінник");
            ScrollToAndClick(Driver.FindElement(By.XPath("//label[contains(., 'Число 2')]")));
            ScrollToAndClick(Driver.FindElement(By.XPath("//label[contains(., 'Число 4')]")));
            ScrollToAndClick(Driver.FindElement(By.XPath("//label[contains(., 'C#')]")));
            ScrollToAndClick(Driver.FindElement(By.Id("submit-quiz-btn")));

            wait.Until(d => d.FindElements(By.Id("result-status")).Count > 0);
            Driver.FindElement(By.Id("result-score")).Text.Should().Contain("4 / 4");
            Driver.FindElement(By.Id("result-percentage")).Text.Should().Contain("100%");
            Driver.FindElement(By.Id("answers-review-section")).Text.Should().NotContain("Пропущено");

            // Act 2: Студент 2 пропускає перше питання й помиляється в другому -> 0% + бейдж «Пропущено»
            Driver.Navigate().GoToUrl(quizUrl);
            Driver.FindElement(By.Id("student-name")).SendKeys("Петро Пропускайло");
            ScrollToAndClick(Driver.FindElement(By.XPath("//label[contains(., 'PHP')]")));
            ScrollToAndClick(Driver.FindElement(By.Id("submit-quiz-btn")));

            wait.Until(d => d.FindElements(By.Id("result-status")).Count > 0);
            Driver.FindElement(By.Id("result-score")).Text.Should().Contain("0 / 4");
            Driver.FindElement(By.Id("result-percentage")).Text.Should().Contain("0%");
            Driver.FindElement(By.Id("result-status")).Text.Should().Contain("Не складено");
            Driver.FindElement(By.Id("answers-review-section")).Text.Should().Contain("Пропущено");

            // Assert: вчитель перевіряє агреговану статистику в журналі (100% + 0% = 50%)
            LoginViaUi(CurrentUsername);

            var resultsBtn = Driver.FindElement(
                By.CssSelector($"a.results-test-btn[data-test-title='{testTitle}']"));
            resultsBtn.Text.Should().Contain("Результати (2)");
            ScrollToAndClick(resultsBtn);

            wait.Until(d => d.Url.Contains("/Tests/Results/", StringComparison.OrdinalIgnoreCase));

            Driver.FindElement(By.Id("stats-total-attempts")).Text.Should().Be("2");
            Driver.FindElement(By.Id("stats-passed-count")).Text.Should().Be("1");
            Driver.FindElement(By.Id("stats-average-percentage")).Text.Should().Contain("50%");

            var tableText = Driver.FindElement(By.Id("attempts-table")).Text;
            tableText.Should().Contain("Іван Відмінник");
            tableText.Should().Contain("Петро Пропускайло");
        }
    }
}