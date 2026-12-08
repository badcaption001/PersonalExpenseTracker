using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using PersonalExpenseTracker.Data;
using PersonalExpenseTracker.DTOs;
using PersonalExpenseTracker.Models;
using System.Net;
using System.Net.Mail;
using System.Security.Cryptography;
using System.Text.Json;

namespace PersonalExpenseTracker.API
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly PasswordHasher<User> _passwordHasher;
        private readonly IDistributedCache _cache;
        private readonly IConfiguration _config;
        private readonly IWebHostEnvironment _env;

        public AuthController(
            ApplicationDbContext context,
            IDistributedCache cache,
            IConfiguration config,
            IWebHostEnvironment env)
        {
            _context = context;
            _passwordHasher = new PasswordHasher<User>();
            _cache = cache;
            _config = config;
            _env = env;
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register(RegisterDTO registerDTO)
        {
            string email = registerDTO.Email.Trim().ToLowerInvariant();

            bool emailExists = await _context.Users
                .AnyAsync(u => u.Email == email);

            if (emailExists)
            {
                return Conflict(new { message = "Email already registered." });
            }

            User user = new User
            {
                FullName = registerDTO.FullName.Trim(),
                Email = email
            };

            user.PasswordHash = _passwordHasher.HashPassword(user, registerDTO.Password);

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            return StatusCode(201, new
            {
                message = "Registration successful!",
                userID = user.UserID,
                fullName = user.FullName,
                email = user.Email
            });
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login(LoginDTO loginDTO)
        {
            string email = loginDTO.Email.Trim().ToLowerInvariant();

            User? user = await _context.Users
                .FirstOrDefaultAsync(u => u.Email == email);

            if (user == null)
            {
                return Unauthorized(new { message = "Invalid email or password." });
            }

            var result = _passwordHasher.VerifyHashedPassword(
                user,
                user.PasswordHash,
                loginDTO.Password
            );

            if (result == PasswordVerificationResult.Failed)
            {
                return Unauthorized(new { message = "Invalid email or password." });
            }

            return Ok(new
            {
                message = "Login successful!",
                userID = user.UserID,
                fullName = user.FullName,
                email = user.Email
            });
        }

        [HttpPost("send-reset-otp")]
        public async Task<IActionResult> SendResetOtp(SendOtpRequest request)
        {
            string email = request.Email.Trim().ToLowerInvariant();

            User? user = await _context.Users
                .FirstOrDefaultAsync(u => u.Email == email);

            if (user == null)
            {
                return NotFound(new { message = "No account found with this email." });
            }

            string otp = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();

            var otpEntry = new OtpCacheEntry
            {
                Otp = otp,
                Attempts = 0
            };

            await _cache.SetStringAsync(
                $"pwd_otp:{email}",
                JsonSerializer.Serialize(otpEntry),
                new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10)
                });

            string? smtpEmail = _config["EmailSettings:SenderEmail"];
            string? smtpPass = _config["EmailSettings:AppPassword"];

            bool smtpConfigured =
                !string.IsNullOrWhiteSpace(smtpEmail) &&
                smtpEmail.Contains('@') &&
                !smtpEmail.Contains("YOUR_", StringComparison.OrdinalIgnoreCase) &&
                !string.IsNullOrWhiteSpace(smtpPass) &&
                !smtpPass.Contains("YOUR_", StringComparison.OrdinalIgnoreCase);

            if (smtpConfigured)
            {
                try
                {
                    string senderEmail = smtpEmail!.Trim();
                    string appPassword = smtpPass!.Replace(" ", "");

                    using var smtp = new SmtpClient("smtp.gmail.com", 587)
                    {
                        EnableSsl = true,
                        UseDefaultCredentials = false,
                        Credentials = new NetworkCredential(senderEmail, appPassword)
                    };

                    var mail = new MailMessage(senderEmail, email)
                    {
                        Subject = "FinTrack Password Reset OTP",
                        Body = $"Hi {user.FullName},\n\nYour FinTrack password reset OTP is: {otp}\n\nThis code expires in 10 minutes."
                    };

                    await smtp.SendMailAsync(mail);

                    return Ok(new
                    {
                        message = "OTP sent to your email! Valid for 10 minutes."
                    });
                }
                catch (Exception ex)
                {
                    if (_env.IsDevelopment())
                    {
                        return StatusCode(500, new
                        {
                            message = $"Email send failed: {ex.Message}"
                        });
                    }
                    return StatusCode(500, new { message = "Unable to send OTP email right now." });
                }
            }

            if (_env.IsDevelopment())
            {
                return Ok(new
                {
                    message = "Dev Mode (SMTP not configured): Use the OTP shown below.",
                    devOtp = otp
                });
            }

            return StatusCode(500, new { message = "Email service is not configured." });
        }

        [HttpPost("verify-reset-otp")]
        public async Task<IActionResult> VerifyResetOtp(VerifyOtpResetRequest request)
        {
            string email = request.Email.Trim().ToLowerInvariant();
            string cacheKey = $"pwd_otp:{email}";

            string? json = await _cache.GetStringAsync(cacheKey);
            if (string.IsNullOrEmpty(json))
            {
                return BadRequest(new { message = "OTP expired or not requested. Please request a new OTP." });
            }

            var otpEntry = JsonSerializer.Deserialize<OtpCacheEntry>(json);
            if (otpEntry == null)
            {
                return BadRequest(new { message = "Invalid OTP state. Please request a new OTP." });
            }

            if (otpEntry.Attempts >= 5)
            {
                await _cache.RemoveAsync(cacheKey);
                return BadRequest(new { message = "Too many wrong attempts. Please request a new OTP." });
            }

            if (otpEntry.Otp != request.OtpCode.Trim())
            {
                otpEntry.Attempts++;
                await _cache.SetStringAsync(
                    cacheKey,
                    JsonSerializer.Serialize(otpEntry),
                    new DistributedCacheEntryOptions
                    {
                        AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10)
                    });

                return BadRequest(new { message = "Invalid OTP code. Please try again." });
            }

            User? user = await _context.Users.FirstOrDefaultAsync(u => u.Email == email);
            if (user == null)
            {
                return NotFound(new { message = "User not found." });
            }

            user.PasswordHash = _passwordHasher.HashPassword(user, request.NewPassword);
            await _context.SaveChangesAsync();
            await _cache.RemoveAsync(cacheKey);

            return Ok(new { message = "Password reset successful!" });
        }
    }

    public class SendOtpRequest
    {
        public string Email { get; set; } = string.Empty;
    }

    public class VerifyOtpResetRequest
    {
        public string Email { get; set; } = string.Empty;
        public string OtpCode { get; set; } = string.Empty;
        public string NewPassword { get; set; } = string.Empty;
    }

    public class OtpCacheEntry
    {
        public string Otp { get; set; } = string.Empty;
        public int Attempts { get; set; }
    }
}