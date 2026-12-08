
namespace PersonalExpenseTracker.ViewModels
{
    public class DailyAllowanceViewModel
    {
        public decimal SalaryAmount { get; set; }

        public decimal FixedExpenses { get; set; }

        public decimal MonthlyExpenses { get; set; }

        public decimal RemainingBalance { get; set; }

        public int RemainingDays { get; set; }

        public decimal DailyAllowance { get; set; }
    }
}
