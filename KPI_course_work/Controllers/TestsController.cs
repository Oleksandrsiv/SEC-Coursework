using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using KPI_course_work.Data;
using KPI_course_work.Models;
using KPI_course_work.Services;
using System.Security.Claims;
using KPI_course_work.ViewModels;
using Microsoft.AspNetCore.Authorization;

namespace KPI_course_work.Controllers
{
    [Authorize]
    public class TestsController : Controller
    {
        private readonly AppDbContext _context;
        private readonly ITestValidator _validator;

        public TestsController(AppDbContext context, ITestValidator validator)
        {
            _context = context;
            _validator = validator;
        }

        private int GetCurrentAuthorId()
        {
            var claimValue = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.Parse(claimValue!);
        }   

        // GET: Tests
        public async Task<IActionResult> Index()
        {
            int authorId = GetCurrentAuthorId();
            var tests = await _context.Tests
                .AsNoTracking()
                .AsSplitQuery()
                .Include(t => t.Questions)
                .Include(t => t.Attempts)
                .Where(t => t.AuthorId == authorId)
                .OrderByDescending(t => t.Id)
                .ToListAsync();

            return View(tests);
        }

        [HttpGet]
        public async Task<IActionResult> Results(int id)
        {
            int authorId = GetCurrentAuthorId();

            var test = await _context.Tests
                .AsNoTracking()
                .Include(t => t.Attempts)
                .FirstOrDefaultAsync(t => t.Id == id && t.AuthorId == authorId);

            if (test == null)
            {
                return NotFound();
            }

            var viewModel = new TestAttemptsViewModel
            {
                TestId = test.Id,
                TestTitle = test.Title,
                Attempts = test.Attempts
                    .OrderByDescending(a => a.CompletedAt)
                    .ToList()
            };

            return View(viewModel);
        }

        // GET: Tests/Create
        public IActionResult Create()
        {
            return View(new Test());
        }

        // POST: Tests/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Test test)
        {
            // Run our strict business logic validation
            if (!_validator.IsTestValidForPublishing(test, out string errorMessage))
            {
                ModelState.AddModelError(string.Empty, errorMessage);
                return View(test);
            }

            if (ModelState.IsValid)
            {
                test.AuthorId = GetCurrentAuthorId();
                _context.Add(test);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            return View(test);
        }

        // GET: Tests/Edit/5
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            int authorId = GetCurrentAuthorId();

            var test = await _context.Tests
                .AsNoTracking()
                .AsSplitQuery()
                .Include(t => t.Questions!)
                    .ThenInclude(q => q.AnswerOptions)
                .FirstOrDefaultAsync(t => t.Id == id && t.AuthorId == authorId);

            if (test == null)
            {
                return NotFound();
            }

            test.Questions = test.Questions!
                .OrderBy(q => q.Id)
                .Select(q =>
                {
                    q.AnswerOptions = q.AnswerOptions.OrderBy(o => o.Id).ToList();
                    return q;
                })
                .ToList();

            return View(test);
        }

        // POST: Tests/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Test updatedTest)
        {
            if (id != updatedTest.Id)
            {
                return BadRequest();
            }

            int authorId = GetCurrentAuthorId();

            var existingTest = await _context.Tests
                .Include(t => t.Questions!)
                    .ThenInclude(q => q.AnswerOptions)
                .FirstOrDefaultAsync(t => t.Id == id && t.AuthorId == authorId);

            if (existingTest == null)
            {
                return NotFound();
            }

            if (!_validator.IsTestValidForPublishing(updatedTest, out string errorMessage))
            {
                ModelState.AddModelError(string.Empty, errorMessage);
                return View(updatedTest);
            }

            if (!ModelState.IsValid)
            {
                return View(updatedTest);
            }

            existingTest.Title = updatedTest.Title;
            existingTest.ShowAnswersAtEnd = updatedTest.ShowAnswersAtEnd;

            // Замінюємо дерево питань і варіантів (TestAttempts прив'язані до TestId і зберігаються)
            if (existingTest.Questions != null && existingTest.Questions.Count > 0)
            {
                _context.RemoveRange(existingTest.Questions);
            }

            existingTest.Questions = updatedTest.Questions!
                .Select(q => new Question
                {
                    Text = q.Text,
                    Type = q.Type,
                    Points = q.Points,
                    AnswerOptions = q.AnswerOptions
                        .Select(o => new AnswerOption
                        {
                            Text = o.Text,
                            IsCorrect = o.IsCorrect
                        })
                        .ToList()
                })
                .ToList();

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        // POST: Tests/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            int authorId = GetCurrentAuthorId();

            var test = await _context.Tests
                .FirstOrDefaultAsync(t => t.Id == id && t.AuthorId == authorId);

            if (test == null)
            {
                return NotFound();
            }

            _context.Tests.Remove(test);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }
    }
}