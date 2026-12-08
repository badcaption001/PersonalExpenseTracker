
using Microsoft.AspNetCore.Mvc;
using PersonalExpenseTracker.ViewModels;
using System.Net.Http.Json;

namespace PersonalExpenseTracker.Controllers
{
    public class SmartFinancialSuggestionController : Controller
    {
        private readonly HttpClient _httpClient;

        public SmartFinancialSuggestionController(IHttpClientFactory factory)
        {
            _httpClient = factory.CreateClient();
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            int? userId = HttpContext.Session.GetInt32("UserID");

            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            int year = DateTime.Now.Year;
            int month = DateTime.Now.Month;

            var financialData =
                await _httpClient.GetFromJsonAsync<DailyAllowanceViewModel>(
                    $"https://localhost:7000/api/DailyAllowance/{userId}/{year}/{month}");

            if (financialData == null)
            {
                return View(new SmartFinancialSuggestionViewModel());
            }

            var model = new SmartFinancialSuggestionViewModel
            {
                SalaryAmount = financialData.SalaryAmount,
                FixedExpenses = financialData.FixedExpenses,
                MonthlyExpenses = financialData.MonthlyExpenses,
                RemainingBalance = financialData.RemainingBalance
            };

            decimal available = Math.Max(0, model.RemainingBalance);

            model.SuggestedSavings = available * 0.30m;
            model.SuggestedEmergencyFund = available * 0.20m;
            model.SuggestedInvestment = available * 0.10m;

            if (available <= 0)
            {
                model.FinancialMessage =
                    "Your expenses have used up your available balance. Focus on reducing expenses first.";

                model.Suggestions.Add(
                    "Review unnecessary spending and reduce expenses.");

                model.Suggestions.Add(
                    "Avoid investing money needed for essential expenses.");
            }
            else if (available < 5000)
            {
                model.FinancialMessage =
                    "You have a small remaining balance. Start with basic savings habits.";

                model.Suggestions.Add(
                    "Start with small savings and build a consistent saving habit.");

                model.Suggestions.Add(
                    "Focus on building an emergency fund before considering investments.");

                model.Suggestions.Add(
                    "Review your monthly expenses to identify unnecessary spending.");
            }
            else
            {
                model.FinancialMessage =
                    "You have money remaining. Consider dividing it between savings, emergency funds and investments.";

                model.Suggestions.Add(
                    "Try saving 30% of your remaining balance.");

                model.Suggestions.Add(
                    "Build an emergency fund for unexpected situations.");

                model.Suggestions.Add(
                    "Learn about SIPs and mutual funds, including their risks, before investing.");

                model.Suggestions.Add(
                    "Review your monthly expenses to identify unnecessary spending.");
            }

            // Spending Analysis
            if (model.SalaryAmount > 0)
            {
                decimal totalExpenses =
                    model.FixedExpenses + model.MonthlyExpenses;

                decimal spendingPercentage =
                    (totalExpenses / model.SalaryAmount) * 100;

                if (spendingPercentage >= 80)
                {
                    model.Suggestions.Add(
                        "Warning: You are spending 80% or more of your salary. Try reducing non-essential expenses.");
                }
                else if (spendingPercentage >= 50)
                {
                    model.Suggestions.Add(
                        "Your spending is moderate. Monitor your expenses to maintain a healthy savings habit.");
                }
                else
                {
                    model.Suggestions.Add(
                        "Good job! Your spending is below 50% of your salary. Continue maintaining this habit.");
                }
            }
            else
            {
                model.Suggestions.Add(
                    "Add your monthly salary to receive personalized spending analysis.");
            }

            return View(model);
        }
    }
}
