using Microsoft.AspNetCore.Mvc;
using System.Net.Http.Json;
using PersonalExpenseTracker.ViewModels;

namespace PersonalExpenseTracker.Controllers
{
    public class MonthlyFinancialSetupController : Controller
    {
        private readonly HttpClient _httpClient;

        public MonthlyFinancialSetupController(IHttpClientFactory factory)
        {
            _httpClient = factory.CreateClient();
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            int? userId = HttpContext.Session.GetInt32("UserID");

            if (userId == null)
                return RedirectToAction("Login", "Account");

            int month = DateTime.Now.Month;
            int year = DateTime.Now.Year;

            var model = new MonthlyFinancialSetupViewModel
            {
                Month = month,
                Year = year
            };

            try
            {
                // 1. Check whether this month's setup is completed (show status badge, don't block editing)
                var setupResponse = await _httpClient.GetAsync(
                    $"https://localhost:7000/api/MonthlyFinancialSetup/{userId}/{year}/{month}");

                if (setupResponse.IsSuccessStatusCode)
                {
                    var setup = await setupResponse.Content
                        .ReadFromJsonAsync<MonthlyFinancialSetupStatusViewModel>();

                    ViewBag.IsSetupCompleted = setup?.IsCompleted ?? false;
                }

                // 2. Load this month's salary safely (won't crash if 404 NotFound)
                var salaryResponse = await _httpClient.GetAsync(
                    $"https://localhost:7000/api/Salaries/{userId}/{year}/{month}");

                if (salaryResponse.IsSuccessStatusCode)
                {
                    var salary = await salaryResponse.Content.ReadFromJsonAsync<SalaryViewModel>();
                    if (salary != null)
                        model.SalaryAmount = salary.SalaryAmount;
                }

                // 3. Load all existing fixed monthly expenses safely
                var expensesResponse = await _httpClient.GetAsync(
                    $"https://localhost:7000/api/FixedMonthlyExpenses/{userId}");

                if (expensesResponse.IsSuccessStatusCode)
                {
                    var expenses = await expensesResponse.Content
                        .ReadFromJsonAsync<List<FixedMonthlyExpenseViewModel>>();

                    model.FixedExpenses = expenses ?? new List<FixedMonthlyExpenseViewModel>();
                }
            }
            catch (HttpRequestException)
            {
                TempData["Error"] = "Unable to connect to the server. Please try again.";
            }

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CompleteSetup(MonthlyFinancialSetupViewModel model)
        {
            int? userId = HttpContext.Session.GetInt32("UserID");

            if (userId == null)
                return RedirectToAction("Login", "Account");

            model.FixedExpenses ??= new List<FixedMonthlyExpenseViewModel>();

            if (!ModelState.IsValid)
                return View("Index", model);

            try
            {
                // 1. Save monthly salary
                var salaryModel = new SalaryViewModel
                {
                    SalaryAmount = model.SalaryAmount,
                    Month = model.Month,
                    Year = model.Year
                };

                var salaryResponse = await _httpClient.PostAsJsonAsync(
                    $"https://localhost:7000/api/Salaries/{userId}",
                    salaryModel);

                if (!salaryResponse.IsSuccessStatusCode)
                {
                    TempData["Error"] = "Unable to save monthly salary.";
                    return View("Index", model);
                }

                // 2. Update existing fixed expenses & add any new dynamic rows
                foreach (var expense in model.FixedExpenses)
                {
                    if (string.IsNullOrWhiteSpace(expense.ExpenseName) || expense.Amount <= 0)
                        continue;

                    if (expense.FixedMonthlyExpenseID > 0)
                    {
                        var updateResponse = await _httpClient.PutAsJsonAsync(
                            $"https://localhost:7000/api/FixedMonthlyExpenses/{expense.FixedMonthlyExpenseID}/{userId}",
                            expense);

                        if (!updateResponse.IsSuccessStatusCode)
                        {
                            TempData["Error"] = "Unable to update an existing fixed expense.";
                            return View("Index", model);
                        }
                    }
                    else
                    {
                        expense.IsActive = true;
                        expense.StartDate = DateTime.Now;

                        var createResponse = await _httpClient.PostAsJsonAsync(
                            $"https://localhost:7000/api/FixedMonthlyExpenses/{userId}",
                            expense);

                        if (!createResponse.IsSuccessStatusCode)
                        {
                            TempData["Error"] = "Unable to add a new fixed expense.";
                            return View("Index", model);
                        }
                    }
                }

                // 3. Add legacy single new expense field if used
                if (!string.IsNullOrWhiteSpace(model.NewExpenseName) &&
                    model.NewExpenseAmount > 0)
                {
                    var newExpense = new FixedMonthlyExpenseViewModel
                    {
                        ExpenseName = model.NewExpenseName,
                        Amount = model.NewExpenseAmount,
                        IsActive = true,
                        StartDate = DateTime.Now
                    };

                    var expenseResponse = await _httpClient.PostAsJsonAsync(
                        $"https://localhost:7000/api/FixedMonthlyExpenses/{userId}",
                        newExpense);

                    if (!expenseResponse.IsSuccessStatusCode)
                    {
                        TempData["Error"] = "Unable to add the new fixed expense.";
                        return View("Index", model);
                    }
                }

                // 4. Mark monthly setup as completed
                var setup = new
                {
                    Month = model.Month,
                    Year = model.Year,
                    IsCompleted = true
                };

                var setupResponse = await _httpClient.PostAsJsonAsync(
                    $"https://localhost:7000/api/MonthlyFinancialSetup/{userId}",
                    setup);

                if (!setupResponse.IsSuccessStatusCode)
                {
                    TempData["Error"] = "Unable to complete monthly setup.";
                    return View("Index", model);
                }

                TempData["Message"] = "Monthly financial setup completed successfully!";
                return RedirectToAction("Index", "Home");
            }
            catch (HttpRequestException)
            {
                TempData["Error"] = "Unable to connect to the server. Please try again.";
                return View("Index", model);
            }
        }
    }
}