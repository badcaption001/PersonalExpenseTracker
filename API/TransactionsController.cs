
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PersonalExpenseTracker.Data;
using PersonalExpenseTracker.DTOs;
using PersonalExpenseTracker.Models;

namespace PersonalExpenseTracker.API
{
    [Route("api/[controller]")]
    [ApiController]
    public class TransactionsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public TransactionsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Add a new transaction
        [HttpPost("{userId:int}")]
        public async Task<IActionResult> AddTransaction(
            int userId,
            TransactionCreateDTO transactionDTO)
        {
            var user = await _context.Users.FindAsync(userId);

            if (user == null)
            {
                return NotFound(new
                {
                    message = "User not found."
                });
            }

            var category = await _context.Categories
                .FirstOrDefaultAsync(c =>
                    c.CategoryID == transactionDTO.CategoryID &&
                    (c.UserID == null || c.UserID == userId));

            if (category == null)
            {
                return BadRequest(new
                {
                    message = "Invalid category."
                });
            }

            var transaction = new Transaction
            {
                UserID = userId,
                CategoryID = transactionDTO.CategoryID,
                Type = transactionDTO.Type,
                Amount = transactionDTO.Amount,
                Description = transactionDTO.Description,
                TransactionDate = transactionDTO.TransactionDate
                    ?? DateTime.Now
            };

            _context.Transactions.Add(transaction);
            await _context.SaveChangesAsync();

            return StatusCode(201, new
            {
                message = "Transaction added successfully!",
                transactionID = transaction.TransactionID,
                userID = transaction.UserID,
                categoryName = category.CategoryName,
                type = transaction.Type,
                amount = transaction.Amount,
                description = transaction.Description,
                transactionDate = transaction.TransactionDate
            });
        }

        // Get all transactions for a user
        [HttpGet("{userId:int}")]
        public async Task<IActionResult> GetTransactions(int userId)
        {
            var user = await _context.Users.FindAsync(userId);

            if (user == null)
            {
                return NotFound(new
                {
                    message = "User not found."
                });
            }

            var transactions = await _context.Transactions
                .Where(t => t.UserID == userId)
                .Include(t => t.Category)
                .OrderByDescending(t => t.TransactionDate)
                .Select(t => new TransactionResponseDTO
                {
                    TransactionID = t.TransactionID,
                    CategoryID = t.CategoryID,
                    CategoryName = t.Category!.CategoryName,
                    Type = t.Type,
                    Amount = t.Amount,
                    Description = t.Description,
                    TransactionDate = t.TransactionDate
                })
                .ToListAsync();

            return Ok(transactions);
        }



        // Update an existing transaction
        [HttpPut("{userId:int}/{transactionId:int}")]
        public async Task<IActionResult> UpdateTransaction(
            int userId,
            int transactionId,
            TransactionUpdateDTO transactionDTO)
        {
            // Find transaction belonging to this user
            var transaction = await _context.Transactions
                .FirstOrDefaultAsync(t =>
                    t.TransactionID == transactionId &&
                    t.UserID == userId);

            if (transaction == null)
            {
                return NotFound(new
                {
                    message = "Transaction not found."
                });
            }

            // Check whether category exists
            var category = await _context.Categories
                .FirstOrDefaultAsync(c =>
                    c.CategoryID == transactionDTO.CategoryID &&
                    (c.UserID == null || c.UserID == userId));

            if (category == null)
            {
                return BadRequest(new
                {
                    message = "Invalid category."
                });
            }

            // Update transaction details
            transaction.CategoryID = transactionDTO.CategoryID;
            transaction.Type = transactionDTO.Type;
            transaction.Amount = transactionDTO.Amount;
            transaction.Description = transactionDTO.Description;
            transaction.TransactionDate = transactionDTO.TransactionDate
                ?? transaction.TransactionDate;

            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Transaction updated successfully!",
                transactionID = transaction.TransactionID,
                categoryName = category.CategoryName,
                type = transaction.Type,
                amount = transaction.Amount,
                description = transaction.Description,
                transactionDate = transaction.TransactionDate
            });
        }



        // Delete a transaction
        [HttpDelete("{userId:int}/{transactionId:int}")]
        public async Task<IActionResult> DeleteTransaction(
            int userId,
            int transactionId)
        {
            // Find transaction belonging to this user
            var transaction = await _context.Transactions
                .FirstOrDefaultAsync(t =>
                    t.TransactionID == transactionId &&
                    t.UserID == userId);

            if (transaction == null)
            {
                return NotFound(new
                {
                    message = "Transaction not found."
                });
            }

            // Delete transaction
            _context.Transactions.Remove(transaction);

            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Transaction deleted successfully!"
            });
        }

        // Get dashboard summary for a user
        [HttpGet("dashboard/{userId:int}")]
        public async Task<IActionResult> GetDashboardSummary(int userId)
        {
            // Check whether user exists
            var user = await _context.Users.FindAsync(userId);

            if (user == null)
            {
                return NotFound(new
                {
                    message = "User not found."
                });
            }

            // Get all transactions for this user
            var transactions = _context.Transactions
                .Where(t => t.UserID == userId);

            // Calculate total income
            decimal totalIncome = await transactions
                .Where(t => t.Type == "Income")
                .SumAsync(t => (decimal?)t.Amount) ?? 0;

            // Calculate total expenses
            decimal totalExpenses = await transactions
                .Where(t => t.Type == "Expense")
                .SumAsync(t => (decimal?)t.Amount) ?? 0;

            // Calculate current balance
            decimal balance = totalIncome - totalExpenses;

            // Count total transactions
            int totalTransactions = await transactions.CountAsync();

            return Ok(new
            {
                totalIncome,
                totalExpenses,
                balance,
                totalTransactions
            });
        }

        [HttpGet("monthly-report/{userId:int}/{year:int}/{month:int}")]
        public async Task<IActionResult> GetMonthlyReport(
            int userId,
            int year,
            int month)
        {
            var user = await _context.Users.FindAsync(userId);

            if (user == null)
            {
                return NotFound(new
                {
                    message = "User not found."
                });
            }

            if (month < 1 || month > 12 || year < 1)
            {
                return BadRequest(new
                {
                    message = "Invalid year or month."
                });
            }

            var transactions = _context.Transactions
                .Where(t =>
                    t.UserID == userId &&
                    t.TransactionDate.Year == year &&
                    t.TransactionDate.Month == month);

            decimal totalIncome = await transactions
                .Where(t => t.Type == "Income")
                .SumAsync(t => (decimal?)t.Amount) ?? 0;

            decimal totalExpenses = await transactions
                .Where(t => t.Type == "Expense")
                .SumAsync(t => (decimal?)t.Amount) ?? 0;

            int totalTransactions = await transactions.CountAsync();

            return Ok(new
            {
                year,
                month,
                totalIncome,
                totalExpenses,
                balance = totalIncome - totalExpenses,
                totalTransactions
            });
        }


        [HttpGet("category-expenses/{userId:int}/{year:int}/{month:int}")]
        public async Task<IActionResult> GetCategoryExpenses(
            int userId, int year, int month)
        {
            var user = await _context.Users.FindAsync(userId);

            if (user == null)
            {
                return NotFound(new { message = "User not found." });
            }

            if (month < 1 || month > 12 || year < 1)
            {
                return BadRequest(new { message = "Invalid year or month." });
            }

            var startDate = new DateTime(year, month, 1);
            var endDate = startDate.AddMonths(1);

            var expenses = await _context.Transactions
                .Where(t =>
                    t.UserID == userId &&
                    t.Type == "Expense" &&
                    t.TransactionDate >= startDate &&
                    t.TransactionDate < endDate)
                .GroupBy(t => t.Category!.CategoryName)
                .Select(group => new
                {
                    CategoryName = group.Key,
                    TotalAmount = group.Sum(t => t.Amount)
                })
                .ToListAsync();

            return Ok(expenses);
        }
        
        // Get expenses for a specific month
        [HttpGet("monthly-expenses/{userId:int}/{year:int}/{month:int}")]
        public async Task<IActionResult> GetMonthlyExpenses(
            int userId,
            int year,
            int month)
        {
            var user = await _context.Users.FindAsync(userId);

            if (user == null)
            {
                return NotFound(new
                {
                    message = "User not found."
                });
            }

            if (month < 1 || month > 12 || year < 1)
            {
                return BadRequest(new
                {
                    message = "Invalid year or month."
                });
            }

            var startDate = new DateTime(year, month, 1);
            var endDate = startDate.AddMonths(1);

            var expenses = await _context.Transactions
                .Where(t =>
                    t.UserID == userId &&
                    t.Type == "Expense" &&
                    t.TransactionDate >= startDate &&
                    t.TransactionDate < endDate)
                .Include(t => t.Category)
                .OrderByDescending(t => t.TransactionDate)
                .Select(t => new TransactionResponseDTO
                {
                    TransactionID = t.TransactionID,
                    CategoryID = t.CategoryID,
                    CategoryName = t.Category!.CategoryName,
                    Type = t.Type,
                    Amount = t.Amount,
                    Description = t.Description,
                    TransactionDate = t.TransactionDate
                })
                .ToListAsync();

            return Ok(expenses);
        }



    }
}
