
using System.ComponentModel.DataAnnotations;

namespace PersonalExpenseTracker.DTOs
{
    public class TransactionCreateDTO
    {
        [Required]
        public int CategoryID { get; set; }

        [Required]
        [RegularExpression("^(Income|Expense)$",
            ErrorMessage = "Type must be Income or Expense.")]
        public string Type { get; set; } = string.Empty;

        [Range(typeof(decimal), "0.01", "9999999999999999.99")]
        public decimal Amount { get; set; }

        [StringLength(255)]
        public string? Description { get; set; }

        public DateTime? TransactionDate { get; set; }
    }
}
