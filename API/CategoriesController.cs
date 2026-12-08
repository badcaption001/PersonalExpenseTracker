
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PersonalExpenseTracker.Data;
using PersonalExpenseTracker.Models;
using PersonalExpenseTracker.ViewModels;

namespace PersonalExpenseTracker.API
{
    [Route("api/[controller]")]
    [ApiController]
    public class CategoriesController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public CategoriesController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Get all available categories for a user
        [HttpGet("{userId:int}")]
        public async Task<IActionResult> GetCategories(int userId)
        {
            var user = await _context.Users.FindAsync(userId);

            if (user == null)
            {
                return NotFound(new
                {
                    message = "User not found."
                });
            }

            var categories = await _context.Categories
                .Where(c => c.UserID == null || c.UserID == userId)
                .Select(c => new
                {
                    c.CategoryID,
                    c.CategoryName
                })
                .ToListAsync();

            return Ok(categories);
        }

        // Add a new category
        [HttpPost("{userId:int}")]
        public async Task<IActionResult> AddCategory(
            int userId, CategoryViewModel model)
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

            var categoryName = model.CategoryName.Trim();

            if (string.IsNullOrWhiteSpace(categoryName))
            {
                return BadRequest(new
                {
                    message = "Category name cannot be empty."
                });
            }

            var category = new Category
            {
                CategoryName = categoryName,
                UserID = userId
            };

            _context.Categories.Add(category);

            await _context.SaveChangesAsync();

            return CreatedAtAction(
                nameof(GetCategories),
                new { userId },
                new
                {
                    category.CategoryID,
                    category.CategoryName
                }
            );
        }


        [HttpDelete("{userId:int}/{categoryId:int}")]
        public async Task<IActionResult> DeleteCategory(
            int userId, int categoryId)
        {
            var category = await _context.Categories
                .FirstOrDefaultAsync(c =>
                    c.CategoryID == categoryId &&
                    c.UserID == userId);

            if (category == null)
            {
                return NotFound(new
                {
                    message = "Personal category not found."
                });
            }

            var hasTransactions = await _context.Transactions
                .AnyAsync(t =>
                    t.CategoryID == categoryId &&
                    t.UserID == userId);

            if (hasTransactions)
            {
                return BadRequest(new
                {
                    message = "This category is already used in transactions. Delete or reassign those transactions first."
                });
            }

            _context.Categories.Remove(category);
            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Category deleted successfully."
            });
        }


    }
}
