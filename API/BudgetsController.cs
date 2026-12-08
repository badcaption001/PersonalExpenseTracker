
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PersonalExpenseTracker.Data;
using PersonalExpenseTracker.Models;
using PersonalExpenseTracker.ViewModels;

namespace PersonalExpenseTracker.API
{
    [Route("api/[controller]")]
    [ApiController]
    public class BudgetsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public BudgetsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Get monthly budget
        [HttpGet("{userId:int}/{year:int}/{month:int}")]
        public async Task<IActionResult> GetBudget(
            int userId, int year, int month)
        {
            var budget = await _context.Budgets
                .FirstOrDefaultAsync(b =>
                    b.UserID == userId &&
                    b.Year == year &&
                    b.Month == month);

            if (budget == null)
            {
                return NotFound(new
                {
                    message = "Budget not found."
                });
            }

            var totalExpenses = await _context.Transactions
                .Where(t =>
                    t.UserID == userId &&
                    t.Type == "Expense" &&
                    t.TransactionDate.Year == year &&
                    t.TransactionDate.Month == month)
                .SumAsync(t => (decimal?)t.Amount) ?? 0;

            return Ok(new
            {
                budget.BudgetID,
                budget.MonthlyLimit,
                budget.Month,
                budget.Year,
                TotalExpenses = totalExpenses,
                RemainingBudget = budget.MonthlyLimit - totalExpenses
            });
        }

        // Create or update monthly budget
        [HttpPost("{userId:int}")]
        public async Task<IActionResult> SaveBudget(
            int userId, BudgetViewModel model)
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

            var budget = await _context.Budgets
                .FirstOrDefaultAsync(b =>
                    b.UserID == userId &&
                    b.Month == model.Month &&
                    b.Year == model.Year);

            if (budget == null)
            {
                budget = new Budget
                {
                    UserID = userId,
                    Month = model.Month,
                    Year = model.Year,
                    MonthlyLimit = model.MonthlyLimit
                };

                _context.Budgets.Add(budget);
            }
            else
            {
                budget.MonthlyLimit = model.MonthlyLimit;
            }

            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Budget saved successfully."
            });
        }
    }
}
