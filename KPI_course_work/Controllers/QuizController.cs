using KPI_course_work.Data;
using KPI_course_work.Services;
using KPI_course_work.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using KPI_course_work.Models;

namespace KPI_course_work.Controllers
{
    public class QuizController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IScoringService _scoringService;

        public QuizController(AppDbContext context, IScoringService scoringService)
        {
            _context = context;
            _scoringService = scoringService;
        }

        // GET: /Quiz/Take/5
        [HttpGet]
        public async Task<IActionResult> Take(int id)
        {
            var test = await _context.Tests
                .AsNoTracking()
                .Include(t => t.Questions!)
                    .ThenInclude(q => q.AnswerOptions)
                .FirstOrDefaultAsync(t => t.Id == id);

            if (test == null)
            {
                return NotFound();
            }

            var orderedQuestions = test.Questions!
                .OrderBy(q => q.Id)
                .Select(q => new QuestionRunViewModel
                {
                    Id = q.Id,
                    Text = q.Text,
                    Type = q.Type,
                    Points = q.Points,
                    Options = q.AnswerOptions
                        .OrderBy(o => o.Id)
                        .Select(o => new AnswerOptionRunViewModel
                        {
                            Id = o.Id,
                            Text = o.Text
                        })
                        .ToList()
                })
                .ToList();

            var viewModel = new TestRunViewModel
            {
                TestId = test.Id,
                Title = test.Title,
                TotalPoints = orderedQuestions.Sum(q => q.Points),
                Questions = orderedQuestions
            };

            return View(viewModel);
        }

        // POST: /Quiz/Submit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Submit(int testId, string studentName, Dictionary<int, List<int>>? answers)
        {
            var test = await _context.Tests
                .AsNoTracking()
                .Include(t => t.Questions!)
                    .ThenInclude(q => q.AnswerOptions)
                .FirstOrDefaultAsync(t => t.Id == testId);

            if (test == null)
            {
                return NotFound();
            }

            var cleanStudentName = string.IsNullOrWhiteSpace(studentName)
                ? "Анонімний студент"
                : studentName.Trim();

            if (cleanStudentName.Length > 100)
            {
                cleanStudentName = cleanStudentName[..100];
            }

            var userAnswers = answers ?? new Dictionary<int, List<int>>();
            var scoreResult = _scoringService.CalculateScore(test, userAnswers);

            var attempt = new TestAttempt
            {
                TestId = test.Id,
                StudentName = cleanStudentName,
                Score = scoreResult.Score,
                MaxScore = scoreResult.MaxScore,
                Percentage = scoreResult.Percentage,
                IsPassed = scoreResult.IsPassed,
                CompletedAt = DateTime.Now
            };

            _context.TestAttempts.Add(attempt);
            await _context.SaveChangesAsync();

            var resultViewModel = new TestResultViewModel
            {
                TestId = test.Id,
                TestTitle = test.Title,
                StudentName = cleanStudentName,
                ShowAnswersAtEnd = test.ShowAnswersAtEnd,
                Result = scoreResult
            };

            if (test.ShowAnswersAtEnd)
            {
                resultViewModel.QuestionReviews = test.Questions!
                    .OrderBy(q => q.Id)
                    .Select(q =>
                    {
                        userAnswers.TryGetValue(q.Id, out var selectedIds);
                        selectedIds ??= [];

                        return new QuestionReviewViewModel
                        {
                            QuestionText = q.Text,
                            Type = q.Type,
                            Points = q.Points,
                            WasAnswered = selectedIds.Count > 0,
                            Options = q.AnswerOptions
                                .OrderBy(o => o.Id)
                                .Select(o => new OptionReviewViewModel
                                {
                                    Text = o.Text,
                                    IsCorrect = o.IsCorrect,
                                    IsSelected = selectedIds.Contains(o.Id)
                                })
                                .ToList()
                        };
                    })
                    .ToList();
            }

            return View("Result", resultViewModel);
        }
    }
}