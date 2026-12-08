
namespace PersonalExpenseTracker.ViewModels
{
    public class SmartFinancialSuggestionViewModel
    {
        public decimal SalaryAmount { get; set; }

        public decimal FixedExpenses { get; set; }

        public decimal MonthlyExpenses { get; set; }

        public decimal RemainingBalance { get; set; }

        public decimal SuggestedSavings { get; set; }

        public decimal SuggestedEmergencyFund { get; set; }

        public decimal SuggestedInvestment { get; set; }

        public string FinancialMessage { get; set; } = string.Empty;

        public List<string> Suggestions { get; set; } = new();
    }
}
