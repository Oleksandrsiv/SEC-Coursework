using System.Security.Claims;
using KPI_course_work.Data;
using KPI_course_work.Models;
using KPI_course_work.ViewModels;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KPI_course_work.Controllers
{
    public class AccountController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IPasswordHasher<Author> _passwordHasher;

        public AccountController(AppDbContext context, IPasswordHasher<Author> passwordHasher)
        {
            _context = context;
            _passwordHasher = passwordHasher;
        }

        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction("Index", "Tests");
            }

            return View(new LoginViewModel { ReturnUrl = returnUrl });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var normalizedUsername = model.Username.Trim().ToLower();
            var author = await _context.Authors
                .FirstOrDefaultAsync(a => a.Username.ToLower() == normalizedUsername);

            if (author == null)
            {
                ModelState.AddModelError(string.Empty, "Невірний логін або пароль.");
                return View(model);
            }

            var verification = _passwordHasher.VerifyHashedPassword(author, author.PasswordHash, model.Password);
            if (verification == PasswordVerificationResult.Failed)
            {
                ModelState.AddModelError(string.Empty, "Невірний логін або пароль.");
                return View(model);
            }

            await SignInAuthorAsync(author, model.RememberMe);

            if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
            {
                return Redirect(model.ReturnUrl);
            }

            return RedirectToAction("Index", "Tests");
        }

        [HttpGet]
        public IActionResult Register()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction("Index", "Tests");
            }

            return View(new RegisterViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var trimmedUsername = model.Username.Trim();
            var normalizedUsername = trimmedUsername.ToLower();

            bool exists = await _context.Authors
                .AnyAsync(a => a.Username.ToLower() == normalizedUsername);

            if (exists)
            {
                ModelState.AddModelError(nameof(model.Username), "Такий логін уже зайнятий.");
                return View(model);
            }

            var author = new Author { Username = trimmedUsername };
            author.PasswordHash = _passwordHasher.HashPassword(author, model.Password);

            _context.Authors.Add(author);
            await _context.SaveChangesAsync();

            await SignInAuthorAsync(author, isPersistent: false);

            return RedirectToAction("Index", "Tests");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction(nameof(Login));
        }

        private async Task SignInAuthorAsync(Author author, bool isPersistent)
        {
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, author.Id.ToString()),
                new(ClaimTypes.Name, author.Username)
            };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);

            var authProperties = new AuthenticationProperties
            {
                IsPersistent = isPersistent
            };

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                principal,
                authProperties);
        }
    }
}