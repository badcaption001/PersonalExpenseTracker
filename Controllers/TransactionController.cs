using ClosedXML.Excel;
using Microsoft.AspNetCore.Mvc;
using System.Net.Http.Json;
using PersonalExpenseTracker.ViewModels;
using System.Linq;
using System.Text;

namespace PersonalExpenseTracker.Controllers
{
    public class TransactionController : Controller
    {
        private readonly HttpClient _httpClient;

        public TransactionController(IHttpClientFactory factory)
        {
            _httpClient = factory.CreateClient();
        }

        [HttpGet]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(string type)
        {
            int? userId = HttpContext.Session.GetInt32("UserID");

            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            ViewBag.TransactionType = type;

            var categories = await _httpClient.GetFromJsonAsync<List<CategoryViewModel>>(
                $"https://localhost:7000/api/Categories/{userId}"
            );

            ViewBag.Categories = categories ?? new List<CategoryViewModel>();

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(TransactionInput model)
        {
            int? userId = HttpContext.Session.GetInt32("UserID");

            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var response = await _httpClient.PostAsJsonAsync(
                $"https://localhost:7000/api/Transactions/{userId}",
                model
            );

            if (response.IsSuccessStatusCode)
            {
                TempData["Message"] = "Transaction added successfully!";
                return RedirectToAction("Index", "Home");
            }

            ViewBag.TransactionType = model.Type;
            ViewBag.Error = "Unable to add transaction. Please check your details.";

            var categories = await _httpClient.GetFromJsonAsync<List<CategoryViewModel>>(
                $"https://localhost:7000/api/Categories/{userId}"
            );

            ViewBag.Categories = categories ?? new List<CategoryViewModel>();

            return View(model);
        }

        [HttpGet]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> History()
        {
            int? userId = HttpContext.Session.GetInt32("UserID");

            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            try
            {
                var transactions = await _httpClient.GetFromJsonAsync<
                    List<TransactionHistoryViewModel>>(
                    $"https://localhost:7000/api/Transactions/{userId}"
                );

                return View(transactions ?? new List<TransactionHistoryViewModel>());
            }
            catch (HttpRequestException)
            {
                ViewBag.Error = "Unable to load transaction history.";
                return View(new List<TransactionHistoryViewModel>());
            }
        }

        // Export transaction history to CSV
        [HttpGet]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ExportCsv()
        {
            int? userId = HttpContext.Session.GetInt32("UserID");

            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            try
            {
                var transactions = await _httpClient.GetFromJsonAsync<
                    List<TransactionHistoryViewModel>>(
                    $"https://localhost:7000/api/Transactions/{userId}"
                );

                transactions ??= new List<TransactionHistoryViewModel>();

                var csv = new StringBuilder();

                csv.AppendLine(
                    "Transaction ID,Category ID,Type,Amount,Description,Date"
                );

                foreach (var item in transactions)
                {
                    string description = (item.Description ?? "")
                        .Replace("\"", "\"\"");

                    csv.AppendLine(
                        $"{item.TransactionID}," +
                        $"{item.CategoryID}," +
                        $"{item.Type}," +
                        $"{item.Amount}," +
                        $"\"{description}\"," +
                        $"{item.TransactionDate:yyyy-MM-dd}"
                    );
                }

                byte[] fileBytes = Encoding.UTF8.GetPreamble()
                    .Concat(Encoding.UTF8.GetBytes(csv.ToString()))
                    .ToArray();

                return File(
                    fileBytes,
                    "text/csv",
                    "TransactionHistory.csv"
                );
            }
            catch (HttpRequestException)
            {
                TempData["Message"] = "Unable to export transactions.";
                return RedirectToAction("History");
            }
        }

        [HttpGet]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id)
        {
            int? userId = HttpContext.Session.GetInt32("UserID");

            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var transactions = await _httpClient.GetFromJsonAsync<
                List<TransactionHistoryViewModel>>(
                $"https://localhost:7000/api/Transactions/{userId}"
            );

            var transaction = transactions?.FirstOrDefault(
                t => t.TransactionID == id
            );

            if (transaction == null)
            {
                return NotFound();
            }

            var model = new TransactionEditViewModel
            {
                TransactionID = transaction.TransactionID,
                CategoryID = transaction.CategoryID,
                Type = transaction.Type,
                Amount = transaction.Amount,
                Description = transaction.Description,
                TransactionDate = transaction.TransactionDate
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(TransactionEditViewModel model)
        {
            int? userId = HttpContext.Session.GetInt32("UserID");

            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var response = await _httpClient.PutAsJsonAsync(
                $"https://localhost:7000/api/Transactions/{userId}/{model.TransactionID}",
                model
            );

            if (response.IsSuccessStatusCode)
            {
                TempData["Message"] = "Transaction updated successfully!";
                return RedirectToAction("History");
            }

            ViewBag.Error = "Unable to update transaction.";
            return View(model);
        }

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
                $"https://localhost:7000/api/Transactions/{userId}/{id}"
            );

            if (response.IsSuccessStatusCode)
            {
                TempData["Message"] = "Transaction deleted successfully!";
            }
            else
            {
                TempData["Message"] = "Unable to delete transaction.";
            }

            return RedirectToAction("History");
        }

        [HttpGet]
        public async Task<IActionResult> ExportExcel()
        {
            int? userId = HttpContext.Session.GetInt32("UserID");

            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            try
            {
                var transactions = await _httpClient.GetFromJsonAsync<
                    List<TransactionHistoryViewModel>>(
                    $"https://localhost:7000/api/Transactions/{userId}"
                );

                transactions ??= new List<TransactionHistoryViewModel>();

                using var workbook = new XLWorkbook();

                var worksheet = workbook.Worksheets.Add("Transactions");

                // Column headings
                worksheet.Cell(1, 1).Value = "Transaction ID";
                worksheet.Cell(1, 2).Value = "Category ID";
                worksheet.Cell(1, 3).Value = "Type";
                worksheet.Cell(1, 4).Value = "Amount";
                worksheet.Cell(1, 5).Value = "Description";
                worksheet.Cell(1, 6).Value = "Date";

                // Heading style
                var header = worksheet.Range("A1:F1");
                header.Style.Font.Bold = true;
                header.Style.Fill.BackgroundColor = XLColor.LightBlue;

                // Transaction data
                int row = 2;

                foreach (var item in transactions)
                {
                    worksheet.Cell(row, 1).Value = item.TransactionID;
                    worksheet.Cell(row, 2).Value = item.CategoryID;
                    worksheet.Cell(row, 3).Value = item.Type;
                    worksheet.Cell(row, 4).Value = item.Amount;
                    worksheet.Cell(row, 5).Value = item.Description ?? "";
                    worksheet.Cell(row, 6).Value = item.TransactionDate;

                    worksheet.Cell(row, 6).Style.DateFormat.Format = "dd-MM-yyyy";

                    row++;
                }

                worksheet.Columns().AdjustToContents();

                using var stream = new MemoryStream();

                workbook.SaveAs(stream);

                return File(
                    stream.ToArray(),
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    "TransactionHistory.xlsx"
                );
            }
            catch (HttpRequestException)
            {
                TempData["Message"] = "Unable to export transactions.";
                return RedirectToAction("History");
            }
        }

    }

    public class TransactionInput
    {
        public int CategoryID { get; set; }
        public string Type { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public string? Description { get; set; }
        public DateTime? TransactionDate { get; set; }
    }

    public class CategoryViewModel
    {
        public int CategoryID { get; set; }
        public string CategoryName { get; set; } = string.Empty;
    }
}
