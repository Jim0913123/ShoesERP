using System.Collections.Concurrent;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RedondoMvcapp.Data;
using RedondoMvcapp.Models;
using RedondoMvcapp.Security;

namespace RedondoMvcapp.Controllers;

public class AccountController : Controller
{
    private const int MaxFailedLoginAttempts = 10;
    private static readonly TimeSpan LoginLockoutDuration = TimeSpan.FromMinutes(15);
    private static readonly ConcurrentDictionary<string, LoginAttemptState> LoginAttempts = new(StringComparer.OrdinalIgnoreCase);
    private readonly ApplicationDbContext _context;

    public AccountController(ApplicationDbContext context)
    {
        _context = context;
    }

    private static readonly ConcurrentDictionary<string, UserAccount> Users = new(StringComparer.OrdinalIgnoreCase)
    {
        ["admin"] = new("admin", "admin123", AppRoles.WarehouseManager, "Manila Warehouse"),
        ["superadmin"] = new("superadmin", "superadmin123", AppRoles.Admin, null),
        ["manager"] = new("manager", "manager123", AppRoles.WarehouseManager, "Quezon City Warehouse"),
        ["inventory"] = new("inventory", "inventory123", AppRoles.InventoryStaff, "Manila Warehouse"),
        ["dispatch"] = new("dispatch", "dispatch123", AppRoles.DispatchStaff, "Manila Warehouse"),
        ["dispatch_marikina"] = new("dispatch_marikina", "dispatch123", AppRoles.DispatchStaff, "Marikina Warehouse"),
        ["dispatch_quezon"] = new("dispatch_quezon", "dispatch123", AppRoles.DispatchStaff, "Quezon City Warehouse"),
        ["dispatch_makati"] = new("dispatch_makati", "dispatch123", AppRoles.DispatchStaff, "Makati Warehouse"),
        ["dispatch_pasig"] = new("dispatch_pasig", "dispatch123", AppRoles.DispatchStaff, "Pasig Warehouse"),
        ["dispatch_taguig"] = new("dispatch_taguig", "dispatch123", AppRoles.DispatchStaff, "Taguig Warehouse"),
        ["dispatch_paranaque"] = new("dispatch_paranaque", "dispatch123", AppRoles.DispatchStaff, "Paranaque Warehouse"),
        ["dispatch_valenzuela"] = new("dispatch_valenzuela", "dispatch123", AppRoles.DispatchStaff, "Valenzuela Warehouse"),
        ["dispatch_caloocan"] = new("dispatch_caloocan", "dispatch123", AppRoles.DispatchStaff, "Caloocan Warehouse"),
        ["dispatch_mandaluyong"] = new("dispatch_mandaluyong", "dispatch123", AppRoles.DispatchStaff, "Mandaluyong Warehouse"),
        ["dispatch_manila"] = new("dispatch_manila", "dispatch123", AppRoles.DispatchStaff, "Manila Warehouse"),
        ["auditor"] = new("auditor", "auditor123", AppRoles.Auditor, "Manila Warehouse")
    };

    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Home");
        }

        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var remoteIpAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
        var attemptKey = GetAttemptKey(model.Username, remoteIpAddress);
        if (IsLockedOut(attemptKey, out var lockedUntil))
        {
            ModelState.AddModelError(string.Empty, $"Too many failed login attempts. Please try again after {lockedUntil.LocalDateTime:t}.");
            return View(model);
        }

        if (!TryGetUser(model.Username, model.Password, out var user))
        {
            var remainingAttempts = RecordFailedAttempt(attemptKey);
            if (remainingAttempts <= 0)
            {
                ModelState.AddModelError(string.Empty, $"Too many failed login attempts. Please try again in {LoginLockoutDuration.TotalMinutes:N0} minutes.");
            }
            else
            {
                ModelState.AddModelError(string.Empty, $"Invalid username or password. {remainingAttempts} attempts remaining.");
            }

            return View(model);
        }

        ClearFailedAttempts(attemptKey);
        ClearFailedAttempts(GetUnregisteredAttemptKey(remoteIpAddress));

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Username),
            new(ClaimTypes.Name, user.Username),
            new(ClaimTypes.Role, user.Role)
        };
        if (!string.IsNullOrWhiteSpace(user.WarehouseId))
        {
            claims.Add(new Claim(WarehouseAccess.WarehouseClaimType, user.WarehouseId));
        }

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal,
            new AuthenticationProperties
            {
                IsPersistent = model.RememberMe,
                ExpiresUtc = model.RememberMe ? DateTimeOffset.UtcNow.AddDays(7) : null
            });
        await AddManualAuditLogAsync(user.Username, user.Role, "Login", "User Management", null, null, null, user.WarehouseId);

        if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
        {
            return Redirect(model.ReturnUrl);
        }

        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult ForgotPassword()
    {
        return View(new ForgotPasswordViewModel());
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public IActionResult ForgotPassword(ForgotPasswordViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var username = model.Username.Trim();
        if (!Users.TryGetValue(username, out var user))
        {
            ModelState.AddModelError(nameof(model.Username), "Username was not found.");
            return View(model);
        }

        Users[username] = user with { Password = model.NewPassword };
        TempData["SuccessMessage"] = "Password reset successfully. Please sign in with your new password.";
        return RedirectToAction(nameof(Login));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await AddManualAuditLogAsync(
            User.Identity?.Name ?? "Unknown",
            User.FindFirstValue(ClaimTypes.Role) ?? "Signed in",
            "Logout",
            "User Management",
            null,
            null,
            null,
            WarehouseAccess.GetAssignedWarehouse(User));
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    public IActionResult ChangePassword()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult ChangePassword(ChangePasswordViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var username = User.Identity?.Name;
        if (string.IsNullOrWhiteSpace(username) || !Users.TryGetValue(username, out var user))
        {
            return Challenge();
        }

        if (user.Password != model.CurrentPassword)
        {
            ModelState.AddModelError(nameof(model.CurrentPassword), "Current password is incorrect.");
            return View(model);
        }

        Users[username] = user with { Password = model.NewPassword };

        TempData["SuccessMessage"] = "Password changed successfully.";
        return RedirectToAction("Index", "Home");
    }

    private static bool TryGetUser(string username, string password, out UserAccount user)
    {
        if (Users.TryGetValue(username, out user!) && user.Password == password)
        {
            return true;
        }

        user = null!;
        return false;
    }

    private static string GetAttemptKey(string username, string? remoteIpAddress)
    {
        if (!string.IsNullOrWhiteSpace(username) && Users.ContainsKey(username.Trim()))
        {
            return $"user:{username.Trim()}";
        }

        return GetUnregisteredAttemptKey(remoteIpAddress);
    }

    private static string GetUnregisteredAttemptKey(string? remoteIpAddress)
    {
        return $"unregistered:{remoteIpAddress ?? "unknown"}";
    }

    private static bool IsLockedOut(string attemptKey, out DateTimeOffset lockedUntil)
    {
        lockedUntil = default;

        if (!LoginAttempts.TryGetValue(attemptKey, out var state))
        {
            return false;
        }

        lock (state)
        {
            if (state.LockedUntil is null)
            {
                return false;
            }

            if (state.LockedUntil <= DateTimeOffset.UtcNow)
            {
                LoginAttempts.TryRemove(attemptKey, out _);
                return false;
            }

            lockedUntil = state.LockedUntil.Value;
            return true;
        }
    }

    private static int RecordFailedAttempt(string attemptKey)
    {
        var state = LoginAttempts.GetOrAdd(attemptKey, _ => new LoginAttemptState());

        lock (state)
        {
            state.FailedAttempts++;

            if (state.FailedAttempts >= MaxFailedLoginAttempts)
            {
                state.LockedUntil = DateTimeOffset.UtcNow.Add(LoginLockoutDuration);
                return 0;
            }

            return MaxFailedLoginAttempts - state.FailedAttempts;
        }
    }

    private static void ClearFailedAttempts(string attemptKey)
    {
        LoginAttempts.TryRemove(attemptKey, out _);
    }

    private async Task AddManualAuditLogAsync(
        string userName,
        string userRole,
        string actionType,
        string module,
        string? recordId,
        string? oldValue,
        string? newValue,
        string? warehouse)
    {
        _context.AuditLogs.Add(new AuditLog
        {
            UserId = userName,
            UserName = userName,
            UserRole = userRole,
            ActionType = actionType,
            Module = module,
            RecordId = recordId,
            OldValue = oldValue,
            NewValue = newValue,
            Warehouse = warehouse ?? "All Warehouses",
            Timestamp = DateTime.UtcNow,
            IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString()
        });
        await _context.SaveChangesAsync();
    }

    private sealed record UserAccount(string Username, string Password, string Role, string? WarehouseId);

    private sealed class LoginAttemptState
    {
        public int FailedAttempts { get; set; }

        public DateTimeOffset? LockedUntil { get; set; }
    }
}
