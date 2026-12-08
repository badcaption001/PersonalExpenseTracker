
using Microsoft.AspNetCore.Mvc;
using System.Net.Http.Json;
using PersonalExpenseTracker.ViewModels;

namespace PersonalExpenseTracker.Controllers
{
    public class FixedMonthlyExpenseController : Controller
    {
        private readonly HttpClient _httpClient;

        public FixedMonthlyExpenseController(IHttpClientFactory factory)
        {
            _httpClient = factory.CreateClient();
        }

        // Display fixed monthly expenses
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            int? userId = HttpContext.Session.GetInt32("UserID");

            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            try
            {
                var expenses = await _httpClient.GetFromJsonAsync<
                    List<FixedMonthlyExpenseViewModel>>(
                    $"https://localhost:7000/api/FixedMonthlyExpenses/{userId}"
                );

                return View(expenses ?? new List<FixedMonthlyExpenseViewModel>());
            }
            catch (HttpRequestException)
            {
                TempData["Error"] = "Unable to load fixed expenses.";
                return View(new List<FixedMonthlyExpenseViewModel>());
            }
        }

        // Add fixed monthly expense
        [HttpPost]
        public async Task<IActionResult> Add(
            FixedMonthlyExpenseViewModel model)
        {
            int? userId = HttpContext.Session.GetInt32("UserID");

            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Please enter valid expense details.";
                return RedirectToAction("Index");
            }

            var response = await _httpClient.PostAsJsonAsync(
                $"https://localhost:7000/api/FixedMonthlyExpenses/{userId}",
                model
            );

            TempData[response.IsSuccessStatusCode ? "Message" : "Error"] =
                response.IsSuccessStatusCode
                    ? "Fixed expense added successfully!"
                    : "Unable to add fixed expense.";

            return RedirectToAction("Index");
        }

        // Pause or resume expense
        [HttpPost]
        public async Task<IActionResult> Toggle(int id)
        {
            int? userId = HttpContext.Session.GetInt32("UserID");

            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var response = await _httpClient.PutAsync(
                $"https://localhost:7000/api/FixedMonthlyExpenses/Toggle/{id}/{userId}",
                null
            );

            TempData[response.IsSuccessStatusCode ? "Message" : "Error"] =
                response.IsSuccessStatusCode
                    ? "Fixed expense status updated!"
                    : "Unable to update expense.";

            return RedirectToAction("Index");
        }

        // Delete fixed expense
        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            int? userId = HttpContext.Session.GetInt32("UserID");

            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var response = await _httpClient.DeleteAsync(
                $"https://localhost:7000/api/FixedMonthlyExpenses/{id}/{userId}"
            );

            TempData[response.IsSuccessStatusCode ? "Message" : "Error"] =
                response.IsSuccessStatusCode
                    ? "Fixed expense deleted successfully!"
                    : "Unable to delete expense.";

            return RedirectToAction("Index");
        }
    }
}
    