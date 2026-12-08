
using Microsoft.AspNetCore.Mvc;
using System.Net.Http.Json;
using PersonalExpenseTracker.ViewModels;

namespace PersonalExpenseTracker.Controllers
{
    public class MonthlyExpenseController : Controller
    {
        private readonly HttpClient _httpClient;

        public MonthlyExpenseController(IHttpClientFactory factory)
        {
            _httpClient = factory.CreateClient();
        }

        // Display this month's expenses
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

            if (selectedMonth < 1 || selectedMonth > 12 ||
                selectedYear < 1)
            {
                return BadRequest("Invalid month or year.");
            }

            try
            {
                var expenses = await _httpClient.GetFromJsonAsync<
                    List<MonthlyExpenseViewModel>>(
                    $"https://localhost:7000/api/Transactions/monthly-expenses/{userId}/{selectedYear}/{selectedMonth}"
                );

                ViewBag.SelectedYear = selectedYear;
                ViewBag.SelectedMonth = selectedMonth;

                return View(expenses ??
                    new List<MonthlyExpenseViewModel>());
            }
            catch (HttpRequestException)
            {
                TempData["Error"] = "Unable to load monthly expenses.";

                ViewBag.SelectedYear = selectedYear;
                ViewBag.SelectedMonth = selectedMonth;

                return View(new List<MonthlyExpenseViewModel>());
            }
        }
    }
}
