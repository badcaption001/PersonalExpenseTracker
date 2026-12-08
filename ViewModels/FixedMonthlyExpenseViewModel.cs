
using System.ComponentModel.DataAnnotations;

namespace PersonalExpenseTracker.ViewModels
{
    public class FixedMonthlyExpenseViewModel
    {
        public int FixedMonthlyExpenseID { get; set; }

        [Required(ErrorMessage = "Please enter expense name")]
        [StringLength(100)]
        public string ExpenseName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please enter amount")]
        [Range(1, 100000000, ErrorMessage = "Enter a valid amount")]
        public decimal Amount { get; set; }

        public DateTime StartDate { get; set; }

        public bool IsActive { get; set; } = true;
    }
}
