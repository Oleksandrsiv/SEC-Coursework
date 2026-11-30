using System.Security.Claims;
using FluentAssertions;
using KPI_course_work.Controllers;
using KPI_course_work.Data;
using KPI_course_work.Models;
using KPI_course_work.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace KPI_course_work.Tests.Controllers
{
    public class TestsControllerTests : IDisposable
    {
        private readonly SqliteConnection _connection;
        private readonly AppDbContext _context;

        public TestsControllerTests()
        {
            _connection = new SqliteConnection("DataSource=:memory:");
            _connection.Open();

            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite(_connection)
                .Options;

            _context = new AppDbContext(options);
            _context.Database.EnsureCreated();
        }

        private TestsController CreateControllerAsAuthor(Author author)
        {
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, author.Id.ToString()),
                new(ClaimTypes.Name, author.Username)
            };
            var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth"));

            return new TestsController(_context, new TestValidator())
            {
                ControllerContext = new ControllerContext
                {
                    HttpContext = new DefaultHttpContext { User = principal }
                }
            };
        }

        private Author SeedAuthor(string username)
        {
            var author = new Author { Username = username, PasswordHash = "hash" };
            _context.Authors.Add(author);
            _context.SaveChanges();
            return author;
        }

        [Fact]
        public async Task Create_SpoofedAuthorId_OverwritesWithAuthenticatedAuthorId()
        {
            var realAuthor = SeedAuthor("real_teacher");
            var victimAuthor = SeedAuthor("victim_teacher");
            var controller = CreateControllerAsAuthor(realAuthor);

            var spoofedTest = new Test
            {
                Title = "Тест зі спробою підміни",
                AuthorId = victimAuthor.Id,
                Questions =
                [
                    new Question
                    {
                        Text = "Питання?",
                        Type = QuestionType.SingleChoice,
                        Points = 1,
                        AnswerOptions =
                        [
                            new AnswerOption { Text = "Так", IsCorrect = true },
                            new AnswerOption { Text = "Ні", IsCorrect = false }
                        ]
                    }
                ]
            };

            var result = await controller.Create(spoofedTest);

            result.Should().BeOfType<RedirectToActionResult>();
            var savedTest = await _context.Tests.SingleAsync();
            savedTest.AuthorId.Should().Be(realAuthor.Id);
            savedTest.AuthorId.Should().NotBe(victimAuthor.Id);
        }

        [Fact]
        public async Task Results_ForeignTestId_ReturnsNotFound()
        {
            var owner = SeedAuthor("owner");
            var intruder = SeedAuthor("intruder");

            var ownerTest = new Test { Title = "Приватний тест", AuthorId = owner.Id };
            _context.Tests.Add(ownerTest);
            await _context.SaveChangesAsync();

            var intruderController = CreateControllerAsAuthor(intruder);
            var result = await intruderController.Results(ownerTest.Id);

            result.Should().BeOfType<NotFoundResult>();
        }

        [Fact]
        public async Task Index_ReturnsOnlyTestsBelongingToCurrentAuthor()
        {
            var author1 = SeedAuthor("author_one");
            var author2 = SeedAuthor("author_two");

            _context.Tests.AddRange(
                new Test { Title = "Тест першого", AuthorId = author1.Id },
                new Test { Title = "Тест другого", AuthorId = author2.Id });
            await _context.SaveChangesAsync();

            var controller = CreateControllerAsAuthor(author1);
            var result = await controller.Index();

            var viewResult = result.Should().BeOfType<ViewResult>().Subject;
            var tests = viewResult.Model.Should().BeAssignableTo<IEnumerable<Test>>().Subject.ToList();
            tests.Should().ContainSingle();
            tests[0].Title.Should().Be("Тест першого");
        }

        public void Dispose()
        {
            _context.Dispose();
            _connection.Dispose();
        }
    }
}