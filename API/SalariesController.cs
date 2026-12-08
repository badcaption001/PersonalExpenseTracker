
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PersonalExpenseTracker.Data;
using PersonalExpenseTracker.Models;
using PersonalExpenseTracker.ViewModels;

namespace PersonalExpenseTracker.API
{
    [Route("api/[controller]")]
    [ApiController]
    public class SalariesController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public SalariesController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Get monthly salary
        [HttpGet("{userId:int}/{year:int}/{month:int}")]
        public async Task<IActionResult> GetSalary(
            int userId, int year, int month)
        {
            var salary = await _context.MonthlySalaries
                .FirstOrDefaultAsync(s =>
                    s.UserID == userId &&
                    s.Year == year &&
                    s.Month == month);

            if (salary == null)
            {
                return NotFound(new
                {
                    message = "Salary not found."
                });
            }

            return Ok(new SalaryViewModel
            {
                SalaryID = salary.SalaryID,
                SalaryAmount = salary.SalaryAmount,
                Month = salary.Month,
                Year = salary.Year
            });
        }

        // Save or update monthly salary
        [HttpPost("{userId:int}")]
        public async Task<IActionResult> SaveSalary(
            int userId, SalaryViewModel model)
        {
            var user = await _context.Users.FindAsync(userId);

            if (user == null)
            {
                return NotFound(new
                {
                    message = "User not found."
                });
            }

            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var salary = await _context.MonthlySalaries
                .FirstOrDefaultAsync(s =>
                    s.UserID == userId &&
                    s.Month == model.Month &&
                    s.Year == model.Year);

            if (salary == null)
            {
                salary = new MonthlySalary
                {
                    UserID = userId,
                    SalaryAmount = model.SalaryAmount,
                    Month = model.Month,
                    Year = model.Year
                };

                _context.MonthlySalaries.Add(salary);
            }
            else
            {
                salary.SalaryAmount = model.SalaryAmount;
            }

            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Monthly salary saved successfully!"
            });
        }
    }
}
