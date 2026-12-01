using KPI_course_work.Data;
using KPI_course_work.Models;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace KPI_course_work.Tests.Controllers
{
    public abstract class BaseControllerTest : IDisposable
    {
        private readonly SqliteConnection _connection;
        protected readonly AppDbContext Context;

        protected BaseControllerTest()
        {
            _connection = new SqliteConnection("DataSource=:memory:");
            _connection.Open();

            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite(_connection)
                .Options;

            Context = new AppDbContext(options);
            Context.Database.EnsureCreated();
        }

        protected Author SeedAuthor(string username)
        {
            var author = new Author { Username = username, PasswordHash = "hash" };
            Context.Authors.Add(author);
            Context.SaveChanges();
            return author;
        }

        protected static Question CreateSingleChoiceQuestion(
            string text = "Питання?",
            int points = 1,
            string correctOption = "Так",
            string wrongOption = "Ні")
        {
            return new Question
            {
                Text = text,
                Type = QuestionType.SingleChoice,
                Points = points,
                AnswerOptions =
                [
                    new AnswerOption { Text = correctOption, IsCorrect = true },
                    new AnswerOption { Text = wrongOption, IsCorrect = false }
                ]
            };
        }

        protected Test SeedTest(
            Author author,
            string title,
            bool showAnswersAtEnd = false,
            List<Question>? questions = null,
            List<TestAttempt>? attempts = null)
        {
            var test = new Test
            {
                Title = title,
                AuthorId = author.Id,
                ShowAnswersAtEnd = showAnswersAtEnd,
                Questions = questions ?? [],
                Attempts = attempts ?? []
            };

            Context.Tests.Add(test);
            Context.SaveChanges();
            return test;
        }

        public void Dispose()
        {
            Context.Dispose();
            _connection.Dispose();
        }
    }
}