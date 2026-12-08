
namespace PersonalExpenseTracker.ViewModels
{
    public class MonthlyExpenseViewModel
    {
        public int TransactionID { get; set; }

        public int CategoryID { get; set; }

        public string CategoryName { get; set; } = string.Empty;

        public string Type { get; set; } = string.Empty;

        public decimal Amount { get; set; }

        public string? Description { get; set; }

        public DateTime TransactionDate { get; set; }
    }
}
