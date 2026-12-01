using System.Security.Claims;
using FluentAssertions;
using KPI_course_work.Controllers;
using KPI_course_work.Models;
using KPI_course_work.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KPI_course_work.Tests.Controllers
{
    public class TestsControllerTests : BaseControllerTest
    {
        private TestsController CreateControllerAsAuthor(Author author)
        {
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, author.Id.ToString()),
                new(ClaimTypes.Name, author.Username)
            };
            var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth"));

            return new TestsController(Context, new TestValidator())
            {
                ControllerContext = new ControllerContext
                {
                    HttpContext = new DefaultHttpContext { User = principal }
                }
            };
        }

        [Fact]
        public async Task Create_SpoofedAuthorId_OverwritesWithAuthenticatedAuthorId()
        {
            // Arrange: зловмисник передає чужий AuthorId у POST-моделі
            var realAuthor = SeedAuthor("real_teacher");
            var victimAuthor = SeedAuthor("victim_teacher");
            var controller = CreateControllerAsAuthor(realAuthor);

            var spoofedTest = new Test
            {
                Title = "Тест зі спробою підміни",
                AuthorId = victimAuthor.Id,
                Questions = [CreateSingleChoiceQuestion()]
            };

            // Act
            var result = await controller.Create(spoofedTest);

            // Assert: сервер примусово прив'язав тест до поточного автентифікованого автора
            result.Should().BeOfType<RedirectToActionResult>();
            var savedTest = await Context.Tests.SingleAsync();
            savedTest.AuthorId.Should().Be(realAuthor.Id);
            savedTest.AuthorId.Should().NotBe(victimAuthor.Id);
        }

        [Fact]
        public async Task Results_ForeignTestId_ReturnsNotFound()
        {
            // Arrange
            var owner = SeedAuthor("owner");
            var intruder = SeedAuthor("intruder");
            var ownerTest = SeedTest(owner, "Приватний тест");
            var intruderController = CreateControllerAsAuthor(intruder);

            // Act
            var result = await intruderController.Results(ownerTest.Id);

            // Assert
            result.Should().BeOfType<NotFoundResult>();
        }

        [Fact]
        public async Task Index_ReturnsOnlyTestsBelongingToCurrentAuthor()
        {
            // Arrange
            var author1 = SeedAuthor("author_one");
            var author2 = SeedAuthor("author_two");
            SeedTest(author1, "Тест першого");
            SeedTest(author2, "Тест другого");
            var controller = CreateControllerAsAuthor(author1);

            // Act
            var result = await controller.Index();

            // Assert
            var viewResult = result.Should().BeOfType<ViewResult>().Subject;
            var tests = viewResult.Model.Should().BeAssignableTo<IEnumerable<Test>>().Subject.ToList();
            tests.Should().ContainSingle();
            tests[0].Title.Should().Be("Тест першого");
        }

        [Fact]
        public async Task Edit_OwnTestWithValidData_UpdatesQuestionsAndPreservesAttempts()
        {
            // Arrange
            var author = SeedAuthor("editor");
            var existingTest = SeedTest(
                author,
                title: "Стара назва",
                showAnswersAtEnd: false,
                questions: [CreateSingleChoiceQuestion("Старе питання", points: 1, correctOption: "А", wrongOption: "Б")],
                attempts:
                [
                    new TestAttempt
                    {
                        StudentName = "Студент 1",
                        Score = 1,
                        MaxScore = 1,
                        Percentage = 100,
                        IsPassed = true,
                        CompletedAt = DateTime.Now
                    }
                ]);

            var controller = CreateControllerAsAuthor(author);
            var updated = new Test
            {
                Id = existingTest.Id,
                Title = "Оновлена назва",
                ShowAnswersAtEnd = true,
                Questions = [CreateSingleChoiceQuestion("Нове питання", points: 5)]
            };

            // Act
            var result = await controller.Edit(existingTest.Id, updated);

            // Assert: питання та метадані оновлено, а історія проходжень збережена
            result.Should().BeOfType<RedirectToActionResult>();

            var reloaded = await Context.Tests
                .AsNoTracking()
                .Include(t => t.Questions!)
                    .ThenInclude(q => q.AnswerOptions)
                .Include(t => t.Attempts)
                .SingleAsync(t => t.Id == existingTest.Id);

            reloaded.Title.Should().Be("Оновлена назва");
            reloaded.ShowAnswersAtEnd.Should().BeTrue();
            reloaded.Questions.Should().ContainSingle(q => q.Text == "Нове питання" && q.Points == 5);
            reloaded.Attempts.Should().ContainSingle(a => a.StudentName == "Студент 1");
        }

        [Fact]
        public async Task Edit_ForeignTestId_ReturnsNotFound()
        {
            // Arrange
            var owner = SeedAuthor("owner_edit");
            var intruder = SeedAuthor("intruder_edit");
            var ownerTest = SeedTest(owner, "Чужий тест");
            var intruderController = CreateControllerAsAuthor(intruder);

            // Act
            var getResult = await intruderController.Edit(ownerTest.Id);
            var postResult = await intruderController.Edit(ownerTest.Id, new Test { Id = ownerTest.Id, Title = "Зламано" });

            // Assert
            getResult.Should().BeOfType<NotFoundResult>();
            postResult.Should().BeOfType<NotFoundResult>();
        }

        [Fact]
        public async Task Delete_OwnTest_RemovesTestAndSubsequentQuizTakeReturnsNotFound()
        {
            // Arrange
            var author = SeedAuthor("deleter");
            var test = SeedTest(author, "На видалення");
            var controller = CreateControllerAsAuthor(author);
            var quizController = new QuizController(Context, new ScoringService());

            // Act
            var deleteResult = await controller.Delete(test.Id);
            var takeResult = await quizController.Take(test.Id);

            // Assert: тест видалено з БД, а повторний запит на проходження повертає 404
            deleteResult.Should().BeOfType<RedirectToActionResult>();
            (await Context.Tests.AnyAsync(t => t.Id == test.Id)).Should().BeFalse();
            takeResult.Should().BeOfType<NotFoundResult>();
        }

        [Fact]
        public async Task Delete_ForeignTestId_ReturnsNotFoundAndKeepsTestInDb()
        {
            // Arrange
            var owner = SeedAuthor("owner_del");
            var intruder = SeedAuthor("intruder_del");
            var ownerTest = SeedTest(owner, "Захищений тест");
            var intruderController = CreateControllerAsAuthor(intruder);

            // Act
            var result = await intruderController.Delete(ownerTest.Id);

            // Assert
            result.Should().BeOfType<NotFoundResult>();
            (await Context.Tests.AnyAsync(t => t.Id == ownerTest.Id)).Should().BeTrue();
        }
    }
}