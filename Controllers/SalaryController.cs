
using Microsoft.AspNetCore.Mvc;
using System.Net.Http.Json;
using PersonalExpenseTracker.ViewModels;

namespace PersonalExpenseTracker.Controllers
{
    public class SalaryController : Controller
    {
        private readonly HttpClient _httpClient;

        public SalaryController(IHttpClientFactory factory)
        {
            _httpClient = factory.CreateClient();
        }

        // Display salary page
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

            try
            {
                var salary = await _httpClient.GetFromJsonAsync<SalaryViewModel>(
                    $"https://localhost:7000/api/Salaries/{userId}/{selectedYear}/{selectedMonth}"
                );

                return View(salary ?? new SalaryViewModel
                {
                    Year = selectedYear,
                    Month = selectedMonth
                });
            }
            catch (HttpRequestException)
            {
                return View(new SalaryViewModel
                {
                    Year = selectedYear,
                    Month = selectedMonth
                });
            }
        }

        // Save monthly salary
        [HttpPost]
        public async Task<IActionResult> Save(SalaryViewModel model)
        {
            int? userId = HttpContext.Session.GetInt32("UserID");

            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Please enter a valid salary amount.";

                return RedirectToAction(
                    "Index",
                    new { year = model.Year, month = model.Month }
                );
            }

            var response = await _httpClient.PostAsJsonAsync(
                $"https://localhost:7000/api/Salaries/{userId}",
                model
            );

            if (response.IsSuccessStatusCode)
            {
                TempData["Message"] = "Monthly salary saved successfully!";
            }
            else
            {
                TempData["Error"] = "Unable to save salary.";
            }

            return RedirectToAction(
                "Index",
                new { year = model.Year, month = model.Month }
            );
        }
    }
}
