using FireGuardIoT.Data;
using FireGuardIoT.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace FireGuardIoT.Controllers;

[Route("admin")]
public sealed class AuthController(SignInManager<ApplicationUser> signInManager, AppDbContext db) : Controller
{
    [HttpGet("login")]
    public IActionResult Login(string? returnUrl = null)
        => User.Identity?.IsAuthenticated == true ? RedirectToAction("Index", "Admin") : View(new LoginViewModel { ReturnUrl = returnUrl });

    [HttpPost("login"), ValidateAntiForgeryToken, EnableRateLimiting("login")]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var result = await signInManager.PasswordSignInAsync(model.Email, model.Password, model.RememberMe, lockoutOnFailure: true);
        db.AuditLogs.Add(new AuditLog
        {
            OccurredAtUtc = DateTime.UtcNow,
            Actor = model.Email,
            DeviceId = "fireguard-uno-01",
            Action = result.Succeeded ? "LoginSucceeded" : "LoginFailed",
            Detail = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown"
        });
        await db.SaveChangesAsync();
        if (result.Succeeded && Url.IsLocalUrl(model.ReturnUrl)) return LocalRedirect(model.ReturnUrl!);
        if (result.Succeeded) return RedirectToAction("Index", "Admin");
        ModelState.AddModelError(string.Empty, result.IsLockedOut ? "Cuenta bloqueada temporalmente." : "Credenciales incorrectas.");
        return View(model);
    }

    [HttpPost("logout"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }
}
