
using System.Security.Cryptography;
using System.Text;
using System.Security.Claims;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

using PlagDet.Data;
using PlagDet.Models;
using PlagDet.Models.ViewModels;

namespace PlagDet.Controllers
{
    public class AccountController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IPasswordHasher<User> _passwordHasher;
        private readonly IWebHostEnvironment _environment;

        public AccountController(
            ApplicationDbContext context,
            IPasswordHasher<User> passwordHasher,
            IWebHostEnvironment environment)
        {
            _context = context;
            _passwordHasher = passwordHasher;
            _environment = environment;
        }

        // ==========================================
        // REGISTER
        // ==========================================

        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            bool emailExists = await _context.Users
                .AnyAsync(u => u.Email == model.Email);

            if (emailExists)
            {
                ModelState.AddModelError(
                    "Email",
                    "This email is already registered.");

                return View(model);
            }

            var user = new User
            {
                Username = model.Username,
                Email = model.Email
            };

            user.PasswordHash =
                _passwordHasher.HashPassword(user, model.Password);

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(RegisterSuccess));
        }

        [HttpGet]
        public IActionResult RegisterSuccess()
        {
            return View();
        }

        // ==========================================
        // LOGIN
        // ==========================================

        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Email == model.Email);

            if (user == null)
            {
                ModelState.AddModelError(
                    nameof(model.Email),
                    "Email address not found. Please enter a registered email.");

                return View(model);
            }

            var result = _passwordHasher.VerifyHashedPassword(
                user,
                user.PasswordHash,
                model.Password);

            if (result == PasswordVerificationResult.Failed)
            {
                ModelState.AddModelError(
                    "",
                    "Invalid email or password.");

                return View(model);
            }

            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, user.UserID.ToString()),
                new(ClaimTypes.Name, user.Username),
                new(ClaimTypes.Email, user.Email)
            };

            var identity = new ClaimsIdentity(
                claims,
                CookieAuthenticationDefaults.AuthenticationScheme);

            var principal = new ClaimsPrincipal(identity);

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                principal,
                new AuthenticationProperties
                {
                    IsPersistent = model.RememberMe
                });

            return RedirectToAction("Index", "Home");
        }

        // ==========================================
        // LOGOUT
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(
                CookieAuthenticationDefaults.AuthenticationScheme);

            return RedirectToAction("Login", "Account");
        }

        // ==========================================
        // SETTINGS - DISPLAY
        // ==========================================

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Settings()
        {
            var userIdValue =
                User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!int.TryParse(userIdValue, out int userId))
                return Forbid();

            var user = await _context.Users.FindAsync(userId);

            if (user == null)
                return NotFound();

            var model = new SettingsViewModel
            {
                Username = user.Username,
                Email = user.Email
            };

            return View(model);
        }

        // ==========================================
        // UPDATE USERNAME ONLY
        // ==========================================

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateUsername(string username)
        {
            var userIdValue =
                User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!int.TryParse(userIdValue, out int userId))
                return Forbid();

            var user = await _context.Users.FindAsync(userId);

            if (user == null)
                return NotFound();

            username = username?.Trim() ?? "";

            if (string.IsNullOrWhiteSpace(username) ||
                username.Length > 50)
            {
                TempData["SettingsError"] =
                    "Please enter a valid username (maximum 50 characters).";

                return RedirectToAction(nameof(Settings));
            }

            user.Username = username;

            await _context.SaveChangesAsync();

            await RefreshUserClaims(user);

            TempData["SettingsSuccess"] =
                "Your username has been updated successfully!";

            return RedirectToAction(nameof(Settings));
        }

        // ==========================================
        // UPDATE EMAIL ONLY
        // ==========================================

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateEmail(
            string email,
            string emailPassword,
            string confirmEmailPassword)
        {
            var userIdValue =
                User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!int.TryParse(userIdValue, out int userId))
                return Forbid();

            var user = await _context.Users.FindAsync(userId);

            if (user == null)
                return NotFound();

            email = email?.Trim() ?? "";

            if (string.IsNullOrWhiteSpace(email) ||
                email.Length > 100 ||
                !new System.ComponentModel.DataAnnotations.EmailAddressAttribute()
                    .IsValid(email))
            {
                TempData["SettingsError"] =
                    "Please enter a valid email address.";

                return RedirectToAction(nameof(Settings));
            }

            if (string.IsNullOrWhiteSpace(emailPassword) ||
                string.IsNullOrWhiteSpace(confirmEmailPassword))
            {
                TempData["SettingsError"] =
                    "Please enter and confirm your current password.";

                return RedirectToAction(nameof(Settings));
            }

            if (emailPassword != confirmEmailPassword)
            {
                TempData["SettingsError"] =
                    "The password fields do not match.";

                return RedirectToAction(nameof(Settings));
            }

            var passwordResult =
                _passwordHasher.VerifyHashedPassword(
                    user,
                    user.PasswordHash,
                    emailPassword);

            if (passwordResult == PasswordVerificationResult.Failed)
            {
                TempData["SettingsError"] =
                    "Your current password is incorrect.";

                return RedirectToAction(nameof(Settings));
            }

            bool emailExists = await _context.Users.AnyAsync(u =>
                u.Email == email &&
                u.UserID != userId);

            if (emailExists)
            {
                TempData["SettingsError"] =
                    "This email is already being used by another account.";

                return RedirectToAction(nameof(Settings));
            }

            user.Email = email;

            await _context.SaveChangesAsync();

            await RefreshUserClaims(user);

            TempData["SettingsSuccess"] =
                "Your email address has been updated successfully!";

            return RedirectToAction(nameof(Settings));
        }

        // ==========================================
        // CHANGE PASSWORD ONLY
        // ==========================================

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(
            string currentPassword,
            string newPassword,
            string confirmNewPassword)
        {
            var userIdValue =
                User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!int.TryParse(userIdValue, out int userId))
                return Forbid();

            var user = await _context.Users.FindAsync(userId);

            if (user == null)
                return NotFound();

            if (string.IsNullOrWhiteSpace(currentPassword) ||
                string.IsNullOrWhiteSpace(newPassword) ||
                string.IsNullOrWhiteSpace(confirmNewPassword))
            {
                TempData["SettingsError"] =
                    "Please complete all password fields.";

                return RedirectToAction(nameof(Settings));
            }

            if (newPassword.Length < 8)
            {
                TempData["SettingsError"] =
                    "Your new password must be at least 8 characters.";

                return RedirectToAction(nameof(Settings));
            }

            if (newPassword != confirmNewPassword)
            {
                TempData["SettingsError"] =
                    "Your new passwords do not match.";

                return RedirectToAction(nameof(Settings));
            }

            var passwordResult =
                _passwordHasher.VerifyHashedPassword(
                    user,
                    user.PasswordHash,
                    currentPassword);

            if (passwordResult == PasswordVerificationResult.Failed)
            {
                TempData["SettingsError"] =
                    "Your current password is incorrect.";

                return RedirectToAction(nameof(Settings));
            }

            user.PasswordHash =
                _passwordHasher.HashPassword(user, newPassword);

            await _context.SaveChangesAsync();

            TempData["SettingsSuccess"] =
                "Your password has been changed successfully!";

            return RedirectToAction(nameof(Settings));
        }

        // ==========================================
        // REFRESH LOGIN CLAIMS
        // ==========================================

        private async Task RefreshUserClaims(User user)
        {
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, user.UserID.ToString()),
                new(ClaimTypes.Name, user.Username),
                new(ClaimTypes.Email, user.Email)
            };

            var identity = new ClaimsIdentity(
                claims,
                CookieAuthenticationDefaults.AuthenticationScheme);

            var principal = new ClaimsPrincipal(identity);

            var authenticationResult =
                await HttpContext.AuthenticateAsync(
                    CookieAuthenticationDefaults.AuthenticationScheme);

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                principal,
                authenticationResult.Properties ??
                new AuthenticationProperties());
        }

        // ==========================================
        // FORGOT PASSWORD - DISPLAY
        // ==========================================

        [AllowAnonymous]
        [HttpGet]
        public IActionResult ForgotPassword()
        {
            return View(new ForgotPasswordViewModel());
        }

        // ==========================================
        // FORGOT PASSWORD - GENERATE RESET LINK
        // ==========================================

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(
            ForgotPasswordViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Email == model.Email);

            if (user == null)
            {
                TempData["EmailNotFound"] = true;

                return RedirectToAction(
                    nameof(ForgotPasswordConfirmation));
            }

            var previousTokens =
                await _context.PasswordResetTokens
                    .Where(t =>
                        t.UserID == user.UserID &&
                        t.UsedAt == null)
                    .ToListAsync();

            foreach (var previousToken in previousTokens)
            {
                previousToken.UsedAt = DateTime.UtcNow;
            }

            string resetToken = Convert.ToBase64String(
                RandomNumberGenerator.GetBytes(32))
                .TrimEnd('=')
                .Replace('+', '-')
                .Replace('/', '_');

            string tokenHash = Convert.ToHexString(
                SHA256.HashData(
                    Encoding.UTF8.GetBytes(resetToken)));

            var resetRecord = new PasswordResetToken
            {
                UserID = user.UserID,
                TokenHash = tokenHash,
                CreatedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddMinutes(30)
            };

            _context.PasswordResetTokens.Add(resetRecord);

            await _context.SaveChangesAsync();

            string resetLink = Url.Action(
                nameof(ResetPassword),
                "Account",
                new
                {
                    email = user.Email,
                    token = resetToken
                },
                Request.Scheme)!;

            if (_environment.IsDevelopment())
            {
                TempData["DevelopmentResetLink"] = resetLink;
            }

            TempData["EmailFound"] = true;

            return RedirectToAction(
                nameof(ForgotPasswordConfirmation));
        }

        // ==========================================
        // FORGOT PASSWORD - CONFIRMATION
        // ==========================================

        [AllowAnonymous]
        [HttpGet]
        public IActionResult ForgotPasswordConfirmation()
        {
            return View();
        }

        // ==========================================
        // RESET PASSWORD - DISPLAY
        // ==========================================

        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> ResetPassword(
            string email,
            string token)
        {
            if (string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(token))
            {
                return View("InvalidResetLink");
            }

            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Email == email);

            if (user == null)
                return View("InvalidResetLink");

            string tokenHash = Convert.ToHexString(
                SHA256.HashData(
                    Encoding.UTF8.GetBytes(token)));

            var resetRecord =
                await _context.PasswordResetTokens
                    .FirstOrDefaultAsync(t =>
                        t.UserID == user.UserID &&
                        t.TokenHash == tokenHash &&
                        t.UsedAt == null &&
                        t.ExpiresAt > DateTime.UtcNow);

            if (resetRecord == null)
                return View("InvalidResetLink");

            return View(new ResetPasswordViewModel
            {
                Email = email,
                Token = token
            });
        }

        // ==========================================
        // RESET PASSWORD - SAVE NEW PASSWORD
        // ==========================================

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(
            ResetPasswordViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Email == model.Email);

            if (user == null)
                return View("InvalidResetLink");

            string tokenHash = Convert.ToHexString(
                SHA256.HashData(
                    Encoding.UTF8.GetBytes(model.Token)));

            var resetRecord =
                await _context.PasswordResetTokens
                    .FirstOrDefaultAsync(t =>
                        t.UserID == user.UserID &&
                        t.TokenHash == tokenHash &&
                        t.UsedAt == null &&
                        t.ExpiresAt > DateTime.UtcNow);

            if (resetRecord == null)
                return View("InvalidResetLink");

            user.PasswordHash =
                _passwordHasher.HashPassword(
                    user,
                    model.NewPassword);

            resetRecord.UsedAt = DateTime.UtcNow;

            var otherTokens =
                await _context.PasswordResetTokens
                    .Where(t =>
                        t.UserID == user.UserID &&
                        t.TokenID != resetRecord.TokenID &&
                        t.UsedAt == null)
                    .ToListAsync();

            foreach (var otherToken in otherTokens)
            {
                otherToken.UsedAt = DateTime.UtcNow;
            }

            await _context.SaveChangesAsync();

            return RedirectToAction(
                nameof(ResetPasswordSuccess));
        }

        // ==========================================
        // RESET PASSWORD - SUCCESS
        // ==========================================

        [AllowAnonymous]
        [HttpGet]
        public IActionResult ResetPasswordSuccess()
        {
            return View();
        }
    }
}
