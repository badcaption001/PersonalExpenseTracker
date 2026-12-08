
using Microsoft.AspNetCore.Mvc;
using System.Net.Http.Json;
using PersonalExpenseTracker.ViewModels;

namespace PersonalExpenseTracker.Controllers
{
    public class BudgetController : Controller
    {
        private readonly HttpClient _httpClient;

        public BudgetController(IHttpClientFactory factory)
        {
            _httpClient = factory.CreateClient();
        }

        // Display budget page
        [HttpGet]
        public async Task<IActionResult> Index(int? year, int? month)
        {
            int? userId = HttpContext.Session.GetInt32("UserID");

            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            int selectedYear = year ?? DateTime.Now.Year;
            int selectedMonth = month ?? DateTime.Now.Month;

            ViewBag.SelectedYear = selectedYear;
            ViewBag.SelectedMonth = selectedMonth;

            var response = await _httpClient.GetAsync(
                $"https://localhost:7000/api/Budgets/{userId}/{selectedYear}/{selectedMonth}"
            );

            if (response.IsSuccessStatusCode)
            {
                var budget = await response.Content.ReadFromJsonAsync<BudgetViewModel>();

                return View(budget ?? new BudgetViewModel
                {
                    Year = selectedYear,
                    Month = selectedMonth
                });
            }

            return View(new BudgetViewModel
            {
                Year = selectedYear,
                Month = selectedMonth
            });
        }

        // Create or update budget
        [HttpPost]
        public async Task<IActionResult> Save(BudgetViewModel model)
        {
            int? userId = HttpContext.Session.GetInt32("UserID");

            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Please enter a valid budget amount.";
                return RedirectToAction(
                    "Index",
                    new { year = model.Year, month = model.Month }
                );
            }

            var response = await _httpClient.PostAsJsonAsync(
                $"https://localhost:7000/api/Budgets/{userId}",
                model
            );

            if (response.IsSuccessStatusCode)
            {
                TempData["Message"] = "Budget saved successfully!";
            }
            else
            {
                TempData["Error"] = "Unable to save budget.";
            }

            return RedirectToAction(
                "Index",
                new { year = model.Year, month = model.Month }
            );
        }
    }
}
