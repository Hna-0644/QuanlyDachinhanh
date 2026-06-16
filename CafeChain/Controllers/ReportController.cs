using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace CafeChain.Controllers;

public class ReportController : Controller
{
    private readonly IConfiguration _configuration;

    public ReportController(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public async Task<IActionResult> Index()
    {
        var connectionString = _configuration.GetConnectionString("DefaultConnection");
        ViewData["ErrorMessage"] = null;

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            ViewData["ErrorMessage"] = "Chuỗi kết nối chưa được cấu hình.";
            return View();
        }

        var builder = new SqlConnectionStringBuilder(connectionString)
        {
            ConnectTimeout = 30,
            Encrypt = false,
            TrustServerCertificate = true
        };

        try
        {
            var reportData = new Dictionary<string, object>();

            await using var connection = new SqlConnection(builder.ConnectionString);
            await connection.OpenAsync();

            // Total Revenue
            await using (var command = new SqlCommand("SELECT ISNULL(SUM(FinalAmount), 0) FROM Orders", connection))
            {
                var result = await command.ExecuteScalarAsync();
                reportData["TotalRevenue"] = result ?? 0;
            }

            // Total Orders
            await using (var command = new SqlCommand("SELECT COUNT(*) FROM Orders", connection))
            {
                var result = await command.ExecuteScalarAsync();
                reportData["TotalOrders"] = result ?? 0;
            }

            // Revenue by Branch
            var branchRevenue = new List<(string BranchName, decimal Revenue)>();
            await using (var command = new SqlCommand(@"
                SELECT b.BranchName, ISNULL(SUM(o.FinalAmount), 0) AS Revenue
                FROM Branches b
                LEFT JOIN Orders o ON b.BranchId = o.BranchId
                GROUP BY b.BranchId, b.BranchName
                ORDER BY Revenue DESC", connection))
            {
                await using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    branchRevenue.Add((reader.GetString(0), reader.GetDecimal(1)));
                }
            }
            reportData["BranchRevenue"] = branchRevenue;

            // Revenue by Payment Method
            var paymentRevenue = new List<(string PaymentMethod, decimal Revenue, int Count)>();
            await using (var command = new SqlCommand(@"
                SELECT PaymentMethod, ISNULL(SUM(FinalAmount), 0), COUNT(*)
                FROM Orders
                GROUP BY PaymentMethod", connection))
            {
                await using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    var method = reader.IsDBNull(0) ? "Chưa xác định" : reader.GetString(0);
                    paymentRevenue.Add((method, reader.GetDecimal(1), reader.GetInt32(2)));
                }
            }
            reportData["PaymentRevenue"] = paymentRevenue;

            ViewData["ReportData"] = reportData;
            return View();
        }
        catch (Exception ex)
        {
            ViewData["ErrorMessage"] = $"Không thể kết nối tới database: {ex.Message}";
            return View();
        }
    }
}
