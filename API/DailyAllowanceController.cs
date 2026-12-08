
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PersonalExpenseTracker.Data;
using PersonalExpenseTracker.ViewModels;

namespace PersonalExpenseTracker.API
{
    [Route("api/[controller]")]
    [ApiController]
    public class DailyAllowanceController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public DailyAllowanceController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet("{userId:int}/{year:int}/{month:int}")]
        public async Task<IActionResult> GetDailyAllowance(
            int userId,
            int year,
            int month)
        {
            var user = await _context.Users.FindAsync(userId);

            if (user == null)
            {
                return NotFound(new { message = "User not found." });
            }

            if (month < 1 || month > 12 || year < 1)
            {
                return BadRequest(new { message = "Invalid month or year." });
            }

            var startDate = new DateTime(year, month, 1);
            var endDate = startDate.AddMonths(1);

            // Get monthly salary
            var salary = await _context.MonthlySalaries
                .FirstOrDefaultAsync(s =>
                    s.UserID == userId &&
                    s.Year == year &&
                    s.Month == month);

            decimal salaryAmount = salary?.SalaryAmount ?? 0;

            // Get active fixed monthly expenses
            decimal fixedExpenses = await _context.FixedMonthlyExpenses
                .Where(e =>
                    e.UserID == userId &&
                    e.IsActive &&
                    e.StartDate < endDate)
                .SumAsync(e => (decimal?)e.Amount) ?? 0;

            // Get this month's manual expenses
            decimal monthlyExpenses = await _context.Transactions
                .Where(t =>
                    t.UserID == userId &&
                    t.Type == "Expense" &&
                    t.TransactionDate >= startDate &&
                    t.TransactionDate < endDate)
                .SumAsync(t => (decimal?)t.Amount) ?? 0;

            // Calculate remaining balance
            decimal remainingBalance =
                salaryAmount - fixedExpenses - monthlyExpenses;

            // Calculate remaining days
            int remainingDays;

            if (year == DateTime.Now.Year &&
                month == DateTime.Now.Month)
            {
                remainingDays =
                    DateTime.DaysInMonth(year, month)
                    - DateTime.Now.Day + 1;
            }
            else
            {
                remainingDays = DateTime.DaysInMonth(year, month);
            }

            decimal dailyAllowance = remainingBalance > 0
                ? remainingBalance / remainingDays
                : 0;

            var result = new DailyAllowanceViewModel
            {
                SalaryAmount = salaryAmount,
                FixedExpenses = fixedExpenses,
                MonthlyExpenses = monthlyExpenses,
                RemainingBalance = remainingBalance,
                RemainingDays = remainingDays,
                DailyAllowance = dailyAllowance
            };

            return Ok(result);
        }
    }
}
