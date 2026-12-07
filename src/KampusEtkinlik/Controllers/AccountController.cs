using KampusEtkinlik.Data;
using KampusEtkinlik.Models;
using KampusEtkinlik.Security;
using KampusEtkinlik.ViewModels;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace KampusEtkinlik.Controllers;

public sealed class AccountController(CampusDbContext db, IPasswordHasher<User> hasher) : Controller
{
    [HttpGet]
    public IActionResult Register() => User.Identity?.IsAuthenticated == true
        ? RedirectToAction("Index", "Home")
        : View(new RegisterForm());

    [HttpPost]
    public async Task<IActionResult> Register(RegisterForm form, CancellationToken cancellationToken)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");

        if (!ModelState.IsValid)
            return View(form);

        var account = new User
        {
            DisplayName = form.DisplayName.Trim(),
            Email = form.Email.Trim(),
            NormalizedEmail = form.Email.Trim().ToUpperInvariant(),
            RoleCode = "Consumer"
        };
        account.PasswordHash = hasher.HashPassword(account, form.Password);
        db.Users.Add(account);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "uq_users_normalized_email" })
        {
            ModelState.AddModelError(nameof(form.Email), "Bu e-posta adresi zaten kayıtlı.");
            return View(form);
        }

        TempData["AccountMessage"] = "Hesabın oluşturuldu. Şimdi giriş yapabilirsin.";
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl) => User.Identity?.IsAuthenticated == true
        ? RedirectToAction("Index", "Home")
        : View(new LoginForm { ReturnUrl = returnUrl });

    [HttpPost]
    public async Task<IActionResult> Login(LoginForm form, CancellationToken cancellationToken)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");

        if (!ModelState.IsValid)
            return View(form);

        var normalizedEmail = form.Email.Trim().ToUpperInvariant();
        var account = await db.Users.SingleOrDefaultAsync(
            user => user.NormalizedEmail == normalizedEmail, cancellationToken);

        var result = account is null
            ? PasswordVerificationResult.Failed
            : hasher.VerifyHashedPassword(account, account.PasswordHash, form.Password);

        if (account is null || result == PasswordVerificationResult.Failed)
        {
            ModelState.AddModelError(string.Empty, "E-posta veya parola hatalı.");
            return View(form);
        }

        if (result == PasswordVerificationResult.SuccessRehashNeeded)
        {
            account.PasswordHash = hasher.HashPassword(account, form.Password);
            await db.SaveChangesAsync(cancellationToken);
        }

        await HttpContext.SignInAsync(CampusCookieEvents.CreatePrincipal(account));
        return Url.IsLocalUrl(form.ReturnUrl)
            ? LocalRedirect(form.ReturnUrl!)
            : RedirectToAction("Index", "Home");
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult Denied()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View();
    }
}
