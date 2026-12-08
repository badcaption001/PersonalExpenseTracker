
using System.ComponentModel.DataAnnotations;

namespace PersonalExpenseTracker.Models
{
    public class MonthlyFinancialSetup
    {
        [Key]
        public int SetupID { get; set; }

        [Required]
        public int UserID { get; set; }

        [Required]
        public int Month { get; set; }

        [Required]
        public int Year { get; set; }

        public bool IsCompleted { get; set; } = false;

        public DateTime SetupDate { get; set; } = DateTime.Now;

        public User? User { get; set; }
    }
}
