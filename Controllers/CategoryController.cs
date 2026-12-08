
using Microsoft.AspNetCore.Mvc;
using System.Net.Http.Json;

namespace PersonalExpenseTracker.Controllers
{
    public class CategoryController : Controller
    {
        private readonly HttpClient _httpClient;

        public CategoryController(IHttpClientFactory factory)
        {
            _httpClient = factory.CreateClient();
        }

        // Display categories
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            int? userId = HttpContext.Session.GetInt32("UserID");

            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var categories = await _httpClient.GetFromJsonAsync<
                List<PersonalExpenseTracker.ViewModels.CategoryViewModel>>(
                $"https://localhost:7000/api/Categories/{userId}"
            );

            return View(
                categories ?? new List<PersonalExpenseTracker.ViewModels.CategoryViewModel>()
            );
        }

        // Add category
        [HttpPost] 
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            PersonalExpenseTracker.ViewModels.CategoryViewModel model)
        {
            int? userId = HttpContext.Session.GetInt32("UserID");

            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Please enter a valid category name.";
                return RedirectToAction("Index");
            }

            var response = await _httpClient.PostAsJsonAsync(
                $"https://localhost:7000/api/Categories/{userId}",
                model
            );

            if (response.IsSuccessStatusCode)
            {
                TempData["Message"] = "Category added successfully!";
            }
            else
            {
                TempData["Error"] = "Unable to add category.";
            }

            return RedirectToAction("Index");
        }

        // Delete category
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            int? userId = HttpContext.Session.GetInt32("UserID");

            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var response = await _httpClient.DeleteAsync(
                $"https://localhost:7000/api/Categories/{userId}/{id}"
            );

            if (response.IsSuccessStatusCode)
            {
                TempData["Message"] = "Category deleted successfully!";
            }
            else
            {
                TempData["Error"] =
                    "Unable to delete category. It may already be used by transactions.";
            }

            return RedirectToAction("Index");
        }
    }
}
