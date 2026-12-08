
using System.ComponentModel.DataAnnotations;

namespace PersonalExpenseTracker.ViewModels
{
    public class SalaryViewModel
    {
        public int SalaryID { get; set; }

        [Required(ErrorMessage = "Please enter your salary")]
        [Range(1, 100000000, ErrorMessage = "Enter a valid salary amount")]
        public decimal SalaryAmount { get; set; }

        [Required]
        [Range(1, 12)]
        public int Month { get; set; }

        [Required]
        [Range(2000, 2100)]
        public int Year { get; set; }
    }
}
