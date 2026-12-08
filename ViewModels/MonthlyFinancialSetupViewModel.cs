
using System.ComponentModel.DataAnnotations;

namespace PersonalExpenseTracker.ViewModels
{
    public class MonthlyFinancialSetupViewModel
    {
        [Required]
        [Range(1, 100000000)]
        public decimal SalaryAmount { get; set; }

        public int Month { get; set; }

        public int Year { get; set; }

        public List<FixedMonthlyExpenseViewModel> FixedExpenses
        {
            get;
            set;
        } = new();

        // For adding a new fixed expense
        public string NewExpenseName { get; set; } = string.Empty;

        public decimal NewExpenseAmount { get; set; }
    }
}
