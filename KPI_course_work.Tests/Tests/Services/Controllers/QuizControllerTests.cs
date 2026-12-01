using FluentAssertions;
using KPI_course_work.Controllers;
using KPI_course_work.Models;
using KPI_course_work.Services;
using KPI_course_work.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KPI_course_work.Tests.Controllers
{
    public class QuizControllerTests : BaseControllerTest
    {
        private readonly QuizController _controller;

        public QuizControllerTests()
        {
            _controller = new QuizController(Context, new ScoringService());
        }

        private Test SeedValidTest()
        {
            var author = SeedAuthor("teacher_1");
            return SeedTest(
                author,
                title: "Контрольна з C#",
                showAnswersAtEnd: true,
                questions: [CreateSingleChoiceQuestion("2 + 2?", points: 3, correctOption: "4", wrongOption: "5")]);
        }

        [Fact]
        public async Task Take_NonExistentTestId_ReturnsNotFound()
        {
            // Arrange: тесту з id = 999 не існує

            // Act
            var result = await _controller.Take(999);

            // Assert
            result.Should().BeOfType<NotFoundResult>();
        }

        [Fact]
        public async Task Take_ExistingTest_ReturnsRunViewModelWithTotalPoints()
        {
            // Arrange
            var test = SeedValidTest();

            // Act
            var result = await _controller.Take(test.Id);

            // Assert
            var viewResult = result.Should().BeOfType<ViewResult>().Subject;
            var model = viewResult.Model.Should().BeOfType<TestRunViewModel>().Subject;
            model.TestId.Should().Be(test.Id);
            model.TotalPoints.Should().Be(3);
            model.Questions.Should().HaveCount(1);
            model.Questions[0].Options.Should().HaveCount(2);
        }

        [Fact]
        public async Task Submit_NonExistentTestId_ReturnsNotFound()
        {
            // Arrange: тесту з id = 999 не існує

            // Act
            var result = await _controller.Submit(999, "Студент", null);

            // Assert
            result.Should().BeOfType<NotFoundResult>();
        }

        [Fact]
        public async Task Submit_EmptyStudentName_FallsBackToAnonymousAndSavesAttempt()
        {
            // Arrange
            var test = SeedValidTest();
            var question = test.Questions!.First();
            var correctOption = question.AnswerOptions.First(o => o.IsCorrect);

            var answers = new Dictionary<int, List<int>>
            {
                [question.Id] = [correctOption.Id]
            };

            // Act
            var result = await _controller.Submit(test.Id, "   ", answers);

            // Assert: порожнє ім'я замінено на «Анонімний студент», а спробу збережено в БД
            var viewResult = result.Should().BeOfType<ViewResult>().Subject;
            viewResult.ViewName.Should().Be("Result");

            var model = viewResult.Model.Should().BeOfType<TestResultViewModel>().Subject;
            model.StudentName.Should().Be("Анонімний студент");
            model.Result.Percentage.Should().Be(100);

            var savedAttempt = await Context.TestAttempts.SingleAsync();
            savedAttempt.StudentName.Should().Be("Анонімний студент");
            savedAttempt.TestId.Should().Be(test.Id);
            savedAttempt.IsPassed.Should().BeTrue();
        }

        [Fact]
        public async Task Submit_SqlInjectionInStudentName_SavesAsPlainTextWithoutCorruptingDb()
        {
            // Arrange
            var test = SeedValidTest();
            const string payload = "' OR 1=1 --; DROP TABLE Tests; --";

            // Act
            var result = await _controller.Submit(test.Id, payload, null);

            // Assert: параметризований запит не пошкодив таблицю Tests
            result.Should().BeOfType<ViewResult>();
            (await Context.Tests.CountAsync()).Should().Be(1);

            var attempt = await Context.TestAttempts.SingleAsync();
            attempt.StudentName.Should().Be(payload);
        }

        [Fact]
        public async Task Submit_XssPayloadInStudentName_HandlesSafelyWithoutServerError()
        {
            // Arrange
            var test = SeedValidTest();
            const string xssPayload = "<script>alert('xss')</script>";

            // Act
            var result = await _controller.Submit(test.Id, xssPayload, null);

            // Assert
            var viewResult = result.Should().BeOfType<ViewResult>().Subject;
            var model = viewResult.Model.Should().BeOfType<TestResultViewModel>().Subject;
            model.StudentName.Should().Be(xssPayload);

            var attempt = await Context.TestAttempts.SingleAsync();
            attempt.StudentName.Should().Be(xssPayload);
        }

        [Fact]
        public async Task Submit_OverlongStudentName_TruncatesTo100CharsWithoutError()
        {
            // Arrange
            var test = SeedValidTest();
            var hugeName = new string('A', 10_000);

            // Act
            var result = await _controller.Submit(test.Id, hugeName, null);

            // Assert: сервер обрізає рядок до 100 символів без помилки 500
            var viewResult = result.Should().BeOfType<ViewResult>().Subject;
            var model = viewResult.Model.Should().BeOfType<TestResultViewModel>().Subject;
            model.StudentName.Should().HaveLength(100);

            var attempt = await Context.TestAttempts.SingleAsync();
            attempt.StudentName.Should().HaveLength(100);
        }

        [Fact]
        public async Task Take_ViewModelContract_DoesNotExposeIsCorrectProperty()
        {
            // Arrange
            var test = SeedValidTest();

            // Act
            var result = await _controller.Take(test.Id);

            // Assert: контракт AnswerOptionRunViewModel не містить поля IsCorrect
            var viewResult = result.Should().BeOfType<ViewResult>().Subject;
            var model = viewResult.Model.Should().BeOfType<TestRunViewModel>().Subject;

            typeof(AnswerOptionRunViewModel).GetProperty("IsCorrect").Should().BeNull();
            model.Questions[0].Options.Should().HaveCount(2);
        }
    }
}