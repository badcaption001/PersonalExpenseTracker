
using Microsoft.AspNetCore.Mvc;
using System.Net.Http.Json;
using PersonalExpenseTracker.ViewModels;

namespace PersonalExpenseTracker.Controllers
{
    public class DailyAllowanceController : Controller
    {
        private readonly HttpClient _httpClient;

        public DailyAllowanceController(IHttpClientFactory factory)
        {
            _httpClient = factory.CreateClient();
        }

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
                var allowance = await _httpClient.GetFromJsonAsync<
                    DailyAllowanceViewModel>(
                    $"https://localhost:7000/api/DailyAllowance/{userId}/{selectedYear}/{selectedMonth}"
                );

                ViewBag.SelectedYear = selectedYear;
                ViewBag.SelectedMonth = selectedMonth;

                return View(allowance ?? new DailyAllowanceViewModel());
            }
            catch (HttpRequestException)
            {
                TempData["Error"] =
                    "Unable to load daily allowance.";

                ViewBag.SelectedYear = selectedYear;
                ViewBag.SelectedMonth = selectedMonth;

                return View(new DailyAllowanceViewModel());
            }
        }
    }
}
