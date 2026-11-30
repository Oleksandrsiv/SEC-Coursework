using FluentAssertions;
using KPI_course_work.Controllers;
using KPI_course_work.Data;
using KPI_course_work.Models;
using KPI_course_work.Services;
using KPI_course_work.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace KPI_course_work.Tests.Controllers
{
    public class QuizControllerTests : IDisposable
    {
        private readonly SqliteConnection _connection;
        private readonly AppDbContext _context;
        private readonly QuizController _controller;

        public QuizControllerTests()
        {
            _connection = new SqliteConnection("DataSource=:memory:");
            _connection.Open();

            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite(_connection)
                .Options;

            _context = new AppDbContext(options);
            _context.Database.EnsureCreated();

            _controller = new QuizController(_context, new ScoringService());
        }

        private Test SeedValidTest()
        {
            var author = new Author { Username = "teacher_1", PasswordHash = "hash" };
            _context.Authors.Add(author);
            _context.SaveChanges();

            var test = new Test
            {
                Title = "Контрольна з C#",
                AuthorId = author.Id,
                ShowAnswersAtEnd = true,
                Questions =
                [
                    new Question
                    {
                        Text = "2 + 2?",
                        Type = QuestionType.SingleChoice,
                        Points = 3,
                        AnswerOptions =
                        [
                            new AnswerOption { Text = "4", IsCorrect = true },
                            new AnswerOption { Text = "5", IsCorrect = false }
                        ]
                    }
                ]
            };

            _context.Tests.Add(test);
            _context.SaveChanges();
            return test;
        }

        [Fact]
        public async Task Take_NonExistentTestId_ReturnsNotFound()
        {
            var result = await _controller.Take(999);

            result.Should().BeOfType<NotFoundResult>();
        }

        [Fact]
        public async Task Take_ExistingTest_ReturnsRunViewModelWithTotalPoints()
        {
            var test = SeedValidTest();

            var result = await _controller.Take(test.Id);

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
            var result = await _controller.Submit(999, "Студент", null);

            result.Should().BeOfType<NotFoundResult>();
        }

        [Fact]
        public async Task Submit_EmptyStudentName_FallsBackToAnonymousAndSavesAttempt()
        {
            var test = SeedValidTest();
            var question = test.Questions!.First();
            var correctOption = question.AnswerOptions.First(o => o.IsCorrect);

            var answers = new Dictionary<int, List<int>>
            {
                [question.Id] = [correctOption.Id]
            };

            var result = await _controller.Submit(test.Id, "   ", answers);

            var viewResult = result.Should().BeOfType<ViewResult>().Subject;
            viewResult.ViewName.Should().Be("Result");

            var model = viewResult.Model.Should().BeOfType<TestResultViewModel>().Subject;
            model.StudentName.Should().Be("Анонімний студент");
            model.Result.Percentage.Should().Be(100);

            var savedAttempt = await _context.TestAttempts.SingleAsync();
            savedAttempt.StudentName.Should().Be("Анонімний студент");
            savedAttempt.TestId.Should().Be(test.Id);
            savedAttempt.IsPassed.Should().BeTrue();
        }

        public void Dispose()
        {
            _context.Dispose();
            _connection.Dispose();
        }
    }
}