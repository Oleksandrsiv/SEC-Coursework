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
    }
}