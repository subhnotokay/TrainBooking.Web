using System.Security.Claims;
using BusBooking.Web.Data;
using BusBooking.Web.Models;
using BusBooking.Web.ViewModels;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace BusBooking.Web.Controllers;

public class AccountController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly IPasswordHasher<User> _passwordHasher;

    public AccountController(ApplicationDbContext context, IPasswordHasher<User> passwordHasher)
    {
        _context = context;
        _passwordHasher = passwordHasher;
    }

    [HttpGet]
    public IActionResult Register() => View(new RegisterViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var email = NormalizeEmail(model.Email);
        if (await _context.Users.AnyAsync(user => user.Email == email, cancellationToken))
        {
            ModelState.AddModelError(nameof(model.Email), "An account with this email already exists.");
            return View(model);
        }

        var user = new User
        {
            FullName = model.FullName.Trim(),
            Email = email,
            Role = UserRoles.Customer
        };
        user.PasswordHash = _passwordHasher.HashPassword(user, model.Password);
        await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        _context.Users.Add(user);
        await _context.SaveChangesAsync(cancellationToken);
        _context.ActivityLogs.Add(new ActivityLog
        {
            UserId = user.UserId,
            ActorEmail = email,
            Action = "AccountRegistered"
        });
        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        TempData["StatusMessage"] = "Your account has been created. Please sign in.";
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null) => View(new LoginViewModel { ReturnUrl = returnUrl });

    [HttpGet]
    public IActionResult AccessDenied() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var email = NormalizeEmail(model.Email);
        var user = await _context.Users.SingleOrDefaultAsync(item => item.Email == email, cancellationToken);
        var passwordVerification = user is not null && user.IsActive
            ? _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, model.Password)
            : PasswordVerificationResult.Failed;
        if (user is null || !user.IsActive || passwordVerification == PasswordVerificationResult.Failed)
        {
            _context.ActivityLogs.Add(new ActivityLog
            {
                ActorEmail = email,
                Action = "LoginFailed",
                Details = "Invalid credentials or inactive account."
            });
            await _context.SaveChangesAsync(cancellationToken);
            ModelState.AddModelError(string.Empty, "Email or password is incorrect.");
            return View(model);
        }

        if (passwordVerification == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = _passwordHasher.HashPassword(user, model.Password);
        }

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString()),
            new Claim(ClaimTypes.Name, user.FullName),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Role, user.Role)
        };
        _context.ActivityLogs.Add(new ActivityLog
        {
            UserId = user.UserId,
            ActorEmail = user.Email,
            Action = "LoginSucceeded"
        });
        await _context.SaveChangesAsync(cancellationToken);
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)),
            new AuthenticationProperties { IsPersistent = true });

        if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
        {
            return Redirect(model.ReturnUrl);
        }

        return RedirectToAction("Index", "Home");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var email = User.FindFirstValue(ClaimTypes.Email);
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        _context.ActivityLogs.Add(new ActivityLog
        {
            UserId = int.TryParse(userId, out var parsedUserId) ? parsedUserId : null,
            ActorEmail = email,
            Action = "Logout"
        });
        await _context.SaveChangesAsync();
        return RedirectToAction("Index", "Home");
    }

    private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();
}