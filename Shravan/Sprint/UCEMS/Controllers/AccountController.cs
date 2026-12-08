using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using UCEMS.Core.Constants;
using UCEMS.Core.Entities;
using UCEMS.Web.ViewModels;

namespace UCEMS.Web.Controllers;

/// <summary>
/// Handles sign-in, sign-out and student self-registration using ASP.NET Core Identity.
/// </summary>
public class AccountController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;

    public AccountController(UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager)
    {
        _userManager = userManager;
        _signInManager = signInManager;
    }

    /// <summary>
    /// Shows the login page, or redirects to the user's dashboard if already signed in.
    /// </summary>
    /// <param name="returnUrl">Local URL to return to after sign-in.</param>
    [HttpGet, AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToDashboard();

        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    /// <summary>
    /// Signs the user in. Unknown and inactive accounts get the same generic error, and 5 failed attempts lock the account. Redirects to <paramref name="returnUrl"/> if it is local; otherwise to the dashboard for the user's role.
    /// </summary>
    /// <param name="model">Email, password and remember-me choice.</param>
    /// <param name="returnUrl">Optional local URL to return to after sign-in.</param>
    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        if (!ModelState.IsValid) return View(model);

        var user = await _userManager.FindByEmailAsync(model.Email.Trim());
        if (user is null || !user.IsActive)
        {
            ModelState.AddModelError(string.Empty, "Invalid email or password.");
            return View(model);
        }

        var result = await _signInManager.PasswordSignInAsync(user, model.Password, model.RememberMe, lockoutOnFailure: true);
        if (result.Succeeded)
        {
            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
                return LocalRedirect(returnUrl);

            var roles = await _userManager.GetRolesAsync(user);
            return roles.Contains(AppRoles.AcademicAdmin)
                ? RedirectToAction("AdminDashboard", "Home")
                : RedirectToAction("StudentDashboard", "Home");
        }

        ModelState.AddModelError(string.Empty,
            result.IsLockedOut ? "Account locked due to failed attempts. Try again later." : "Invalid email or password.");
        return View(model);
    }

    /// <summary>
    /// Signs the user out and returns to the login page.
    /// </summary>
    [HttpPost, Authorize, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return RedirectToAction(nameof(Login));
    }

    /// <summary>
    /// Shows the access denied page with HTTP 403.
    /// </summary>
    [HttpGet, AllowAnonymous]
    public IActionResult AccessDenied()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View();
    }

    private IActionResult RedirectToDashboard() =>
        User.IsInRole(AppRoles.AcademicAdmin)
            ? RedirectToAction("AdminDashboard", "Home")
            : RedirectToAction("StudentDashboard", "Home");

    /// <summary>
    /// Shows the student registration form, or redirects to the dashboard if already signed in.
    /// </summary>
    [HttpGet, AllowAnonymous]
    public IActionResult Register()
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToDashboard();
        return View();
    }

    /// <summary>
    /// Creates a student account and signs it in. Email and roll number must be unique, and the Student role is always assigned on the server, never taken from input.
    /// </summary>
    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var email = model.Email.Trim();
        var roll = model.StudentRollNumber.Trim().ToUpperInvariant();

        if (await _userManager.FindByEmailAsync(email) is not null)
        {
            ModelState.AddModelError(nameof(model.Email), "An account with this email already exists.");
            return View(model);
        }

        if (_userManager.Users.Any(u => u.StudentRollNumber == roll))
        {
            ModelState.AddModelError(nameof(model.StudentRollNumber), "This Student Roll Number is already registered.");
            return View(model);
        }

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = model.FullName.Trim(),
            StudentRollNumber = roll,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        var result = await _userManager.CreateAsync(user, model.Password);
        if (!result.Succeeded)
        {
            foreach (var err in result.Errors)
                ModelState.AddModelError(string.Empty, err.Description);
            return View(model);
        }

        // ALWAYS assign Student role server-side!
        await _userManager.AddToRoleAsync(user, AppRoles.Student);
        await _signInManager.SignInAsync(user, isPersistent: false);

        TempData["Success"] = $"Welcome, {user.FullName}! Your student account has been created.";
        return RedirectToAction("StudentDashboard", "Home");
    }
}