using Microsoft.AspNetCore.Mvc;
using PersonalExpenseTracker.ViewModels;
using System.Net.Http.Json;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace PersonalExpenseTracker.Controllers
{
    public class HomeController : Controller
    {
        private readonly HttpClient _httpClient;

        public HomeController(IHttpClientFactory factory)
        {
            _httpClient = factory.CreateClient();
        }

        // Dashboard
        public async Task<IActionResult> Index()
        {
            int? userId = HttpContext.Session.GetInt32("UserID");

            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            int currentYear = DateTime.Now.Year;
            int currentMonth = DateTime.Now.Month;

            var model = new DashboardViewModel();
            var budget = new BudgetViewModel
            {
                Year = currentYear,
                Month = currentMonth
            };

            decimal monthlySalary = 0;
            decimal totalFixedExpenses = 0;
            int activeFixedCount = 0;

            try
            {
                var dashResponse = await _httpClient.GetAsync(
                    $"https://localhost:7000/api/Transactions/dashboard/{userId}");

                if (dashResponse.IsSuccessStatusCode)
                {
                    model = await dashResponse.Content.ReadFromJsonAsync<DashboardViewModel>() ?? model;
                }

                var budgetResponse = await _httpClient.GetAsync(
                    $"https://localhost:7000/api/Budgets/{userId}/{currentYear}/{currentMonth}");

                if (budgetResponse.IsSuccessStatusCode)
                {
                    budget = await budgetResponse.Content.ReadFromJsonAsync<BudgetViewModel>() ?? budget;
                }

                // Fetch Monthly Salary from SQL
                var salaryResponse = await _httpClient.GetAsync(
                    $"https://localhost:7000/api/Salaries/{userId}/{currentYear}/{currentMonth}");

                if (salaryResponse.IsSuccessStatusCode)
                {
                    var salary = await salaryResponse.Content.ReadFromJsonAsync<SalaryViewModel>();
                    if (salary != null)
                        monthlySalary = salary.SalaryAmount;
                }

                // Fetch Active Fixed Monthly Expenses from SQL
                var fixedResponse = await _httpClient.GetAsync(
                    $"https://localhost:7000/api/FixedMonthlyExpenses/{userId}");

                if (fixedResponse.IsSuccessStatusCode)
                {
                    var fixedList = await fixedResponse.Content
                        .ReadFromJsonAsync<List<FixedMonthlyExpenseViewModel>>()
                        ?? new List<FixedMonthlyExpenseViewModel>();

                    var activeFixed = fixedList.Where(f => f.IsActive).ToList();
                    activeFixedCount = activeFixed.Count;
                    totalFixedExpenses = activeFixed.Sum(f => f.Amount);
                }
            }
            catch (HttpRequestException)
            {
                ViewBag.Error = "Unable to connect to the server to load full dashboard data.";
            }

            ViewBag.Budget = budget;
            ViewBag.MonthlySalary = monthlySalary;
            ViewBag.TotalFixedExpenses = totalFixedExpenses;
            ViewBag.ActiveFixedCount = activeFixedCount;

            return View(model);
        }

        // Monthly Report with Category Expenses
        [HttpGet]
        public async Task<IActionResult> MonthlyReport(int? year, int? month)
        {
            int? userId = HttpContext.Session.GetInt32("UserID");

            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            int selectedYear = year ?? DateTime.Now.Year;
            int selectedMonth = month ?? DateTime.Now.Month;

            try
            {
                var model = await _httpClient.GetFromJsonAsync<MonthlyReportViewModel>(
                    $"https://localhost:7000/api/Transactions/monthly-report/{userId}/{selectedYear}/{selectedMonth}"
                );

                var categoryExpenses = await _httpClient.GetFromJsonAsync<
                    List<CategoryExpenseViewModel>>(
                    $"https://localhost:7000/api/Transactions/category-expenses/{userId}/{selectedYear}/{selectedMonth}"
                );

                ViewBag.SelectedYear = selectedYear;
                ViewBag.SelectedMonth = selectedMonth;

                ViewBag.CategoryExpenses = categoryExpenses
                    ?? new List<CategoryExpenseViewModel>();

                return View(model ?? new MonthlyReportViewModel());
            }
            catch (HttpRequestException)
            {
                ViewBag.Error = "Unable to load monthly report.";
                return View(new MonthlyReportViewModel());
            }
        }

        [HttpGet]
        public async Task<IActionResult> ExportMonthlyReport(int? year, int? month)
        {
            int? userId = HttpContext.Session.GetInt32("UserID");

            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            int selectedYear = year ?? DateTime.Now.Year;
            int selectedMonth = month ?? DateTime.Now.Month;

            try
            {
                var model = await _httpClient.GetFromJsonAsync<MonthlyReportViewModel>(
                    $"https://localhost:7000/api/Transactions/monthly-report/{userId}/{selectedYear}/{selectedMonth}"
                );

                var categoryExpenses = await _httpClient.GetFromJsonAsync<
                    List<CategoryExpenseViewModel>>(
                    $"https://localhost:7000/api/Transactions/category-expenses/{userId}/{selectedYear}/{selectedMonth}"
                );

                model ??= new MonthlyReportViewModel();
                categoryExpenses ??= new List<CategoryExpenseViewModel>();

                byte[] pdfBytes = Document.Create(document =>
                {
                    document.Page(page =>
                    {
                        page.Size(PageSizes.A4);
                        page.Margin(35);

                        page.Header()
                            .Text("Personal Expense Tracker")
                            .FontSize(22)
                            .Bold();

                        page.Content().Column(column =>
                        {
                            column.Spacing(12);

                            column.Item()
                                .Text($"Monthly Expense Report - {selectedMonth}/{selectedYear}")
                                .FontSize(16)
                                .Bold();

                            column.Item().Text(
                                $"Total Income: Rs. {model.TotalIncome:N2}");

                            column.Item().Text(
                                $"Total Expenses: Rs. {model.TotalExpenses:N2}");

                            column.Item().Text(
                                $"Balance: Rs. {model.Balance:N2}");

                            column.Item().Text(
                                $"Total Transactions: {model.TotalTransactions}");

                            column.Item()
                                .PaddingTop(15)
                                .Text("Category-wise Expenses")
                                .FontSize(16)
                                .Bold();

                            column.Item().Table(table =>
                            {
                                table.ColumnsDefinition(columns =>
                                {
                                    columns.RelativeColumn();
                                    columns.RelativeColumn();
                                });

                                table.Header(header =>
                                {
                                    header.Cell().Element(CellStyle)
                                        .Text("Category").Bold();

                                    header.Cell().Element(CellStyle)
                                        .Text("Amount (Rs.)").Bold();
                                });

                                foreach (var item in categoryExpenses)
                                {
                                    table.Cell().Element(CellStyle)
                                        .Text(item.CategoryName);

                                    table.Cell().Element(CellStyle)
                                        .Text(item.TotalAmount.ToString("N2"));
                                }
                            });
                        });

                        page.Footer()
                            .AlignCenter()
                            .Text(text =>
                            {
                                text.Span("Page ");
                                text.CurrentPageNumber();
                            });
                    });
                }).GeneratePdf();

                return File(
                    pdfBytes,
                    "application/pdf",
                    "MonthlyExpenseReport.pdf"
                );
            }
            catch (HttpRequestException)
            {
                TempData["Error"] = "Unable to generate monthly report PDF.";

                return RedirectToAction(
                    "MonthlyReport",
                    new { year = selectedYear, month = selectedMonth }
                );
            }
        }

        static IContainer CellStyle(IContainer container)
        {
            return container
                .Border(1)
                .BorderColor(Colors.Grey.Lighten2)
                .Padding(5);
        }
    }
}