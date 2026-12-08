
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PersonalExpenseTracker.Data;
using PersonalExpenseTracker.Models;

namespace PersonalExpenseTracker.API
{
    [Route("api/[controller]")]
    [ApiController]
    public class MonthlyFinancialSetupController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public MonthlyFinancialSetupController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Check monthly setup status
        [HttpGet("{userId:int}/{year:int}/{month:int}")]
        public async Task<IActionResult> GetSetupStatus(
            int userId, int year, int month)
        {
            var setup = await _context.MonthlyFinancialSetups
                .FirstOrDefaultAsync(s =>
                    s.UserID == userId &&
                    s.Year == year &&
                    s.Month == month);

            return Ok(new
            {
                IsCompleted = setup?.IsCompleted ?? false
            });
        }

        // Save monthly setup completion
        [HttpPost("{userId:int}")]
        public async Task<IActionResult> CompleteSetup(
            int userId, MonthlyFinancialSetup model)
        {
            var user = await _context.Users.FindAsync(userId);

            if (user == null)
                return NotFound(new { message = "User not found." });

            if (model.Month < 1 || model.Month > 12 ||
                model.Year < 2000 || model.Year > 2100)
            {
                return BadRequest(new { message = "Invalid month or year." });
            }

            var setup = await _context.MonthlyFinancialSetups
                .FirstOrDefaultAsync(s =>
                    s.UserID == userId &&
                    s.Year == model.Year &&
                    s.Month == model.Month);

            if (setup == null)
            {
                setup = new MonthlyFinancialSetup
                {
                    UserID = userId,
                    Month = model.Month,
                    Year = model.Year,
                    IsCompleted = true,
                    SetupDate = DateTime.Now
                };

                _context.MonthlyFinancialSetups.Add(setup);
            }
            else
            {
                setup.IsCompleted = true;
                setup.SetupDate = DateTime.Now;
            }

            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Monthly financial setup completed successfully!"
            });
        }
    }
}
