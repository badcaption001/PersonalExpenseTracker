using Microsoft.AspNetCore.Mvc;
using PersonalExpenseTracker.ViewModels;
using System.Net.Http.Json;
using PersonalExpenseTracker.DTOs;

namespace PersonalExpenseTracker.Controllers
{
    public class AccountController : Controller
    {
        private readonly HttpClient _httpClient;

        public AccountController(IHttpClientFactory httpClientFactory)
        {
            _httpClient = httpClientFactory.CreateClient();
        }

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
            {
                return View(model);
            }

            var response = await _httpClient.PostAsJsonAsync(
                "https://localhost:7000/api/Auth/login",
                model
            );

            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<LoginResponse>();

                HttpContext.Session.SetInt32("UserID", result!.UserID);
                HttpContext.Session.SetString("FullName", result.FullName);

                var now = DateTime.Now;
                var setupResponse = await _httpClient.GetAsync(
                    $"https://localhost:7000/api/MonthlyFinancialSetup/{result.UserID}/{now.Year}/{now.Month}"
                );

                if (setupResponse.IsSuccessStatusCode)
                {
                    var setupStatus = await setupResponse.Content.ReadFromJsonAsync<SetupStatusResponse>();
                    if (setupStatus == null || !setupStatus.IsCompleted)
                    {
                        return RedirectToAction("Index", "MonthlyFinancialSetup");
                    }
                }

                return RedirectToAction("Index", "Home");
            }

            ModelState.AddModelError("", "Invalid email or password.");
            return View(model);
        }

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
            {
                return View(model);
            }

            var response = await _httpClient.PostAsJsonAsync(
                "https://localhost:7000/api/Auth/register",
                model
            );

            if (response.IsSuccessStatusCode)
            {
                TempData["Message"] = "Registration successful! Please login.";
                return RedirectToAction("Login");
            }

            ModelState.AddModelError("", "Registration failed. Email may already exist.");
            return View(model);
        }

        [HttpGet]
        public IActionResult ForgotPassword()
        {
            return View(new ForgotPasswordViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SendResetOtp(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                ViewBag.Error = "Please enter your registered email address.";
                return View("ForgotPassword", new ForgotPasswordViewModel());
            }

                var response = await _httpClient.PostAsJsonAsync(
                "https://localhost:7000/api/Auth/send-reset-otp",
                new { Email = email.Trim() }
            );

            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<OtpApiResponse>();
                ViewBag.OtpSent = true;
                ViewBag.OtpMessage = result?.Message ?? "OTP sent to your email!";
                ViewBag.DevOtp = result?.DevOtp;

                return View("ForgotPassword", new ForgotPasswordViewModel
                {
                    Email = email.Trim()
                });
            }

            var error = await response.Content.ReadFromJsonAsync<OtpApiResponse>();
            ViewBag.Error = error?.Message ?? "No account found with this email.";
            return View("ForgotPassword", new ForgotPasswordViewModel { Email = email.Trim() });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
        {
            ViewBag.OtpSent = true;

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var payload = new
            {
                model.Email,
                model.OtpCode,
                model.NewPassword
            };

            var response = await _httpClient.PostAsJsonAsync(
                "https://localhost:7000/api/Auth/verify-reset-otp",
                payload
            );

            if (response.IsSuccessStatusCode)
            {
                TempData["Message"] = "Password reset successful! Please sign in with your new password.";
                return RedirectToAction("Login");
            }

            var error = await response.Content.ReadFromJsonAsync<OtpApiResponse>();
            ModelState.AddModelError("", error?.Message ?? "Invalid or expired OTP.");
            return View(model);
        }

        [HttpGet]
        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            TempData["Message"] = "You have been logged out successfully.";
            return RedirectToAction("Login", "Account");
        }
    }

    public class LoginResponse
    {
        public int UserID { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
    }

    public class SetupStatusResponse
    {
        public bool IsCompleted { get; set; }
    }

    public class OtpApiResponse
    {
        public string? Message { get; set; }
        public string? DevOtp { get; set; }
    }
}