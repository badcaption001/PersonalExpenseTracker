
using Microsoft.EntityFrameworkCore;
using PersonalExpenseTracker.Models;

namespace PersonalExpenseTracker.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<User> Users { get; set; }

        public DbSet<Transaction> Transactions { get; set; }

        public DbSet<Category> Categories { get; set; }

        public DbSet<Budget> Budgets { get; set; }

        public DbSet<MonthlySalary> MonthlySalaries { get; set; }
        public DbSet<FixedMonthlyExpense> FixedMonthlyExpenses { get; set; }

        public DbSet<MonthlyFinancialSetup> MonthlyFinancialSetups { get; set; }
    }
}
