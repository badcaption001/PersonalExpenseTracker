using System.ComponentModel.DataAnnotations;

namespace PersonalExpenseTracker.ViewModels
{
    public class TransactionEditViewModel
    {
        public int TransactionID { get; set; }

        [Required]
        public int CategoryID { get; set; }

        [Required]
        public string Type { get; set; } = string.Empty;

        [Range(typeof(decimal), "0.01", "9999999999999999.99")]
        public decimal Amount { get; set; }

        public string? Description { get; set; }

        public DateTime TransactionDate { get; set; }
    }
}