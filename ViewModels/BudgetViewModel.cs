
using System.ComponentModel.DataAnnotations;

namespace PersonalExpenseTracker.ViewModels
{
    public class BudgetViewModel
    {
        public int BudgetID { get; set; }

        [Required(ErrorMessage = "Monthly budget is required")]
        [Range(1, 10000000, ErrorMessage = "Enter a valid budget amount")]
        public decimal MonthlyLimit { get; set; }

        [Required]
        [Range(1, 12)]
        public int Month { get; set; }

        [Required]
        [Range(2000, 2100)]
        public int Year { get; set; }

        public decimal TotalExpenses { get; set; }

        public decimal RemainingBudget { get; set; }
    }
}
