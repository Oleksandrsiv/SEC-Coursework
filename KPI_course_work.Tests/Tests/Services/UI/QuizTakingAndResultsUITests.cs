using FluentAssertions;
using KPI_course_work.Models;
using OpenQA.Selenium;

namespace KPI_course_work.Tests.UI
{
    public class QuizTakingAndResultsUITests : BaseUITest
    {
        private void SubmitQuizAttemptViaUi(string studentName, params string[] optionTexts)
        {
            Driver.FindElement(By.Id("student-name")).SendKeys(studentName);

            foreach (var optionText in optionTexts)
            {
                ScrollToAndClick(Driver.FindElement(By.XPath($"//label[contains(., '{optionText}')]")));
            }

            ScrollToAndClick(Driver.FindElement(By.Id("submit-quiz-btn")));
            Wait().Until(d => d.FindElements(By.Id("result-status")).Count > 0);
        }

        private void OpenResultsJournalViaUi(string testTitle, int expectedAttemptsCount)
        {
            var resultsBtn = Driver.FindElement(
                By.CssSelector($"a.results-test-btn[data-test-title='{testTitle}']"));
            resultsBtn.Text.Should().Contain($"Результати ({expectedAttemptsCount})");

            ScrollToAndClick(resultsBtn);
            Wait().Until(d => d.Url.Contains("/Tests/Results/", StringComparison.OrdinalIgnoreCase));
        }

        [Fact]
        public void FullCycle_AnonymousStudentPassesQuiz_ShowsReview_AndSavesToTeacherResults()
        {
            // Arrange: учитель створює тест із показом відповідей, копіює URL і виходить
            var testTitle = UniqueName("QuizPass");
            const string studentName = "Олександр Сіверин, КП-41";

            CreateTestViaUi(
                title: testTitle,
                questionText: "Столиця України?",
                option1: "Київ",
                option2: "Львів",
                showAnswersAtEnd: true);

            Driver.FindElement(By.CssSelector($"a.results-test-btn[data-test-title='{testTitle}']"))
                .Text.Should().Contain("Результати (0)");

            var quizUrl = Driver.FindElement(
                By.CssSelector($"button.share-test-btn[data-test-title='{testTitle}']"))
                .GetAttribute("data-share-url");
            quizUrl.Should().Contain("/Quiz/Take/");

            LogoutViaUi();

            // Act: анонімний студент відкриває посилання напряму та проходить тест
            Driver.Navigate().GoToUrl(quizUrl!);
            Driver.Url.Should().Contain("/Quiz/Take/");
            SubmitQuizAttemptViaUi(studentName, "Київ");

            // Assert (екран студента)
            Driver.FindElement(By.Id("result-student-name")).Text.Should().Be(studentName);
            Driver.FindElement(By.Id("result-status")).Text.Should().Contain("Складено");
            Driver.FindElement(By.Id("result-score")).Text.Should().Contain("1 / 1");
            Driver.FindElement(By.Id("result-percentage")).Text.Should().Contain("100%");
            Driver.FindElement(By.Id("answers-review-section")).Displayed.Should().BeTrue();
            Driver.FindElements(By.Id("answers-hidden-notice")).Should().BeEmpty();

            // Assert (журнал результатів учителя)
            LoginViaUi(CurrentUsername);
            OpenResultsJournalViaUi(testTitle, expectedAttemptsCount: 1);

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
            var testTitle = UniqueName("QuizFail");
            const string studentName = "Студент Тестовий";

            CreateTestViaUi(
                title: testTitle,
                questionText: "2 + 2 = ?",
                option1: "4",
                option2: "5",
                showAnswersAtEnd: false);

            // Act: перехід через кнопку «Пройти» та вибір неправильного варіанта
            var takeBtn = Driver.FindElement(
                By.XPath($"//tr[td[contains(text(), '{testTitle}')]]//a[contains(text(), 'Пройти')]"));
            ScrollToAndClick(takeBtn);
            Wait().Until(d => d.Url.Contains("/Quiz/Take/", StringComparison.OrdinalIgnoreCase));

            SubmitQuizAttemptViaUi(studentName, "5");

            // Assert (результат студента)
            Driver.FindElement(By.Id("result-status")).Text.Should().Contain("Не складено");
            Driver.FindElement(By.Id("result-score")).Text.Should().Contain("0 / 1");
            Driver.FindElement(By.Id("result-percentage")).Text.Should().Contain("0%");
            Driver.FindElement(By.Id("answers-hidden-notice")).Displayed.Should().BeTrue();
            Driver.FindElements(By.Id("answers-review-section")).Should().BeEmpty();

            // Assert (журнал учителя)
            Driver.Navigate().GoToUrl(TestsIndexUrl);
            OpenResultsJournalViaUi(testTitle, expectedAttemptsCount: 1);

            Driver.FindElement(By.Id("stats-total-attempts")).Text.Should().Be("1");
            Driver.FindElement(By.Id("stats-passed-count")).Text.Should().Be("0");
            Driver.FindElement(By.Id("stats-average-percentage")).Text.Should().Contain("0%");
            Driver.FindElement(By.Id("attempts-table")).Text.Should().Contain("Не складено");
        }

        [Fact]
        public void MultipleChoiceAndMultipleAttempts_CalculatesAverageAndShowsSkippedBadge()
        {
            // Arrange: тест із Multiple Choice (2 бали) та Single Choice (2 бали)
            var testTitle = UniqueName("MultiAvg");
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
            LogoutViaUi();

            // Act 1: Студент 1 відповідає правильно на обидва питання -> 100%
            Driver.Navigate().GoToUrl(quizUrl);
            SubmitQuizAttemptViaUi("Іван Відмінник", "Число 2", "Число 4", "C#");

            Driver.FindElement(By.Id("result-score")).Text.Should().Contain("4 / 4");
            Driver.FindElement(By.Id("result-percentage")).Text.Should().Contain("100%");
            Driver.FindElement(By.Id("answers-review-section")).Text.Should().NotContain("Пропущено");

            // Act 2: Студент 2 пропускає перше питання й помиляється в другому -> 0% + бейдж «Пропущено»
            Driver.Navigate().GoToUrl(quizUrl);
            SubmitQuizAttemptViaUi("Петро Пропускайло", "PHP");

            Driver.FindElement(By.Id("result-score")).Text.Should().Contain("0 / 4");
            Driver.FindElement(By.Id("result-percentage")).Text.Should().Contain("0%");
            Driver.FindElement(By.Id("result-status")).Text.Should().Contain("Не складено");
            Driver.FindElement(By.Id("answers-review-section")).Text.Should().Contain("Пропущено");

            // Assert: агрегована статистика в журналі вчителя (100% + 0% = 50%)
            LoginViaUi(CurrentUsername);
            OpenResultsJournalViaUi(testTitle, expectedAttemptsCount: 2);

            Driver.FindElement(By.Id("stats-total-attempts")).Text.Should().Be("2");
            Driver.FindElement(By.Id("stats-passed-count")).Text.Should().Be("1");
            Driver.FindElement(By.Id("stats-average-percentage")).Text.Should().Contain("50%");

            var tableText = Driver.FindElement(By.Id("attempts-table")).Text;
            tableText.Should().Contain("Іван Відмінник");
            tableText.Should().Contain("Петро Пропускайло");
        }

        [Fact]
        public void QuizPageAndResult_DoesNotLeakIsCorrectInHtml_AndEscapesXssInStudentName()
        {
            // Arrange
            var testTitle = UniqueName("SecCheck");
            var testId = SeedSimpleSingleChoiceTest(
                title: testTitle,
                questionText: "Перевірка безпеки?",
                correctOption: "Правильно",
                wrongOption: "Помилка");

            const string xssPayload = "<script>window.__xssExecuted = true;</script>";
            LogoutViaUi();

            // Act: відкриваємо тест і надсилаємо XSS-рядок у полі імені студента
            Driver.Navigate().GoToUrl($"{BaseUrl}/Quiz/Take/{testId}");
            var quizHtml = Driver.PageSource;

            SubmitQuizAttemptViaUi(xssPayload, "Правильно");
            var xssExecuted = ((IJavaScriptExecutor)Driver).ExecuteScript("return window.__xssExecuted === true;");

            // Assert: у HTML немає витоку IsCorrect, а скрипт не виконався та екранувався як текст
            quizHtml.Should().NotContainEquivalentOf("IsCorrect");
            xssExecuted.Should().Be(false);
            Driver.FindElement(By.Id("result-student-name")).Text.Should().Be(xssPayload);
        }
    }
}