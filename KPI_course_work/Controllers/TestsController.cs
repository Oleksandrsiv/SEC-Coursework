using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using KPI_course_work.Data;
using KPI_course_work.Models;
using KPI_course_work.Services;

namespace KPI_course_work.Controllers
{
    public class TestsController : Controller
    {
        private readonly AppDbContext _context;
        private readonly ITestValidator _validator;

        public TestsController(AppDbContext context, ITestValidator validator)
        {
            _context = context;
            _validator = validator;
        }

        // GET: Tests
        public async Task<IActionResult> Index()
        {
            // Eager loading questions to display the count in the UI table
            var tests = await _context.Tests
                .Include(t => t.Questions)
                .ToListAsync();
            
            return View(tests);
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
                _context.Add(test);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            return View(test);
        }
    }
}