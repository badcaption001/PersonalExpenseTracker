
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PersonalExpenseTracker.Data;
using PersonalExpenseTracker.Models;

namespace PersonalExpenseTracker.API
{
    [Route("api/[controller]")]
    [ApiController]
    public class FixedMonthlyExpensesController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public FixedMonthlyExpensesController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Get all fixed expenses for a user
        [HttpGet("{userId:int}")]
        public async Task<IActionResult> GetExpenses(int userId)
        {
            var expenses = await _context.FixedMonthlyExpenses
                .Where(e => e.UserID == userId)
                .OrderBy(e => e.ExpenseName)
                .ToListAsync();

            return Ok(expenses);
        }

        // Add a fixed monthly expense
        [HttpPost("{userId:int}")]
        public async Task<IActionResult> AddExpense(
            int userId, FixedMonthlyExpense model)
        {
            var user = await _context.Users.FindAsync(userId);

            if (user == null)
            {
                return NotFound(new { message = "User not found." });
            }

            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            model.FixedMonthlyExpenseID = 0;
            model.UserID = userId;
            model.StartDate = DateTime.Now;
            model.IsActive = true;

            _context.FixedMonthlyExpenses.Add(model);

            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Fixed monthly expense added successfully!"
            });
        }

        // Update a fixed monthly expense
        [HttpPut("{id:int}/{userId:int}")]
        public async Task<IActionResult> UpdateExpense(
            int id, int userId, FixedMonthlyExpense model)
        {
            var expense = await _context.FixedMonthlyExpenses
                .FirstOrDefaultAsync(e =>
                    e.FixedMonthlyExpenseID == id &&
                    e.UserID == userId);

            if (expense == null)
            {
                return NotFound(new { message = "Expense not found." });
            }

            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            expense.ExpenseName = model.ExpenseName;
            expense.Amount = model.Amount;

            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Fixed monthly expense updated successfully!"
            });
        }

        // Pause or resume a fixed monthly expense
        [HttpPut("Toggle/{id:int}/{userId:int}")]
        public async Task<IActionResult> ToggleExpense(
            int id, int userId)
        {
            var expense = await _context.FixedMonthlyExpenses
                .FirstOrDefaultAsync(e =>
                    e.FixedMonthlyExpenseID == id &&
                    e.UserID == userId);

            if (expense == null)
            {
                return NotFound(new { message = "Expense not found." });
            }

            expense.IsActive = !expense.IsActive;

            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = expense.IsActive
                    ? "Expense resumed successfully!"
                    : "Expense paused successfully!",
                isActive = expense.IsActive
            });
        }

        // Delete a fixed monthly expense
        [HttpDelete("{id:int}/{userId:int}")]
        public async Task<IActionResult> DeleteExpense(
            int id, int userId)
        {
            var expense = await _context.FixedMonthlyExpenses
                .FirstOrDefaultAsync(e =>
                    e.FixedMonthlyExpenseID == id &&
                    e.UserID == userId);

            if (expense == null)
            {
                return NotFound(new { message = "Expense not found." });
            }

            _context.FixedMonthlyExpenses.Remove(expense);

            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Fixed monthly expense deleted successfully!"
            });
        }
    }
}
