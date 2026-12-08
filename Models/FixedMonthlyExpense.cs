
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PersonalExpenseTracker.Models
{
    public class FixedMonthlyExpense
    {
        [Key]
        public int FixedMonthlyExpenseID { get; set; }

        [Required]
        public int UserID { get; set; }

        [Required]
        [StringLength(100)]
        public string ExpenseName { get; set; } = string.Empty;

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        [Range(1, 100000000)]
        public decimal Amount { get; set; }

        [Required]
        public DateTime StartDate { get; set; } = DateTime.Now;

        public bool IsActive { get; set; } = true;

        public User? User { get; set; }
    }
}
