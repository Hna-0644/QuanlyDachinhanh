using System.Data;
using System.IO;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using CafeChain.Models;

namespace CafeChain.Controllers;

public class PlatformController : Controller
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<PlatformController> _logger;

    public PlatformController(IConfiguration configuration, ILogger<PlatformController> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<IActionResult> Index(string? message = null)
    {
        var (platforms, errorMessage) = await GetPlatformsAsync();
        var branches = await GetBranchesAsync();

        if (!string.IsNullOrEmpty(errorMessage))
        {
            ViewData["ErrorMessage"] = errorMessage;
        }

        if (!string.IsNullOrEmpty(message))
        {
            ViewData["SuccessMessage"] = message;
        }

        ViewData["Branches"] = branches;
        return View(platforms);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(int branchId, string platformName)
    {
        if (string.IsNullOrWhiteSpace(platformName))
        {
            return RedirectToAction("Index", new { message = "Tên nền tảng không được để trống." });
        }

        var connectionString = _configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return RedirectToAction("Index", new { message = "Chuỗi kết nối chưa được cấu hình." });
        }

        var builder = new SqlConnectionStringBuilder(connectionString)
        {
            ConnectTimeout = 30,
            Encrypt = false,
            TrustServerCertificate = true
        };

        try
        {
            await using var connection = new SqlConnection(builder.ConnectionString);
            await connection.OpenAsync();

            await using var command = new SqlCommand(@"
                INSERT INTO Platforms (BranchId, PlatformName, IsActive)
                VALUES (@branchId, @platformName, 1)", connection);
            command.Parameters.AddWithValue("@branchId", branchId);
            command.Parameters.AddWithValue("@platformName", platformName);

            await command.ExecuteNonQueryAsync();
            return RedirectToAction("Index", new { message = "Thêm nền tảng thành công." });
        }
        catch (Exception ex)
        {
            return RedirectToAction("Index", new { message = $"Không thể thêm nền tảng: {ex.Message}" });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var connectionString = _configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return RedirectToAction("Index", new { message = "Chuỗi kết nối chưa được cấu hình." });
        }

        var builder = new SqlConnectionStringBuilder(connectionString)
        {
            ConnectTimeout = 30,
            Encrypt = false,
            TrustServerCertificate = true
        };

        try
        {
            await using var connection = new SqlConnection(builder.ConnectionString);
            await connection.OpenAsync();

            await using var command = new SqlCommand("DELETE FROM Platforms WHERE PlatformId = @id", connection);
            command.Parameters.AddWithValue("@id", id);
            var rowsAffected = await command.ExecuteNonQueryAsync();

            if (rowsAffected == 0)
            {
                return RedirectToAction("Index", new { message = "Nền tảng không tồn tại hoặc đã bị xóa." });
            }

            return RedirectToAction("Index", new { message = "Xóa nền tảng thành công." });
        }
        catch (SqlException ex) when (ex.Number == 547)
        {
            return RedirectToAction("Index", new { message = "Không thể xóa nền tảng vì còn dữ liệu tham chiếu." });
        }
        catch (Exception ex)
        {
            return RedirectToAction("Index", new { message = $"Không thể xóa nền tảng: {ex.Message}" });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Upload(int branchId, int platformId, IFormFile file)
    {
        if (file == null || file.Length == 0)
        {
            return RedirectToAction("Index", new { message = "Vui lòng chọn file Excel để upload." });
        }

        var orders = new List<SapoOrder>();
        try
        {
            using var stream = new MemoryStream();
            await file.CopyToAsync(stream);
            stream.Position = 0;

            using var workbook = new XLWorkbook(stream);
            var worksheet = workbook.Worksheets.FirstOrDefault();
            if (worksheet == null)
            {
                return RedirectToAction("Index", new { message = "File Excel không chứa worksheet." });
            }

            var rows = worksheet.RangeUsed();
            if (rows == null)
            {
                return RedirectToAction("Index", new { message = "File Excel không chứa dữ liệu." });
            }

            int rowCount = rows.RowCount();
            for (int i = 2; i <= rowCount; i++)
            {
                var row = worksheet.Row(i);
                var orderId = row.Cell(1).Value.ToString();
                var orderDateStr = row.Cell(2).Value.ToString();
                var totalStr = row.Cell(3).Value.ToString();
                var discountStr = row.Cell(4).Value.ToString();
                var finalStr = row.Cell(5).Value.ToString();
                var status = row.Cell(6).Value.ToString();
                var payment = row.Cell(7).Value.ToString();

                if (string.IsNullOrWhiteSpace(orderId))
                {
                    continue;
                }

                if (!decimal.TryParse(totalStr, out var total))
                    total = 0;
                if (!decimal.TryParse(discountStr, out var discount))
                    discount = 0;
                if (!decimal.TryParse(finalStr, out var final))
                    final = 0;
                if (!DateTime.TryParse(orderDateStr, out var orderDate))
                    orderDate = DateTime.Now;

                orders.Add(new SapoOrder
                {
                    OrderId = orderId,
                    OrderDate = orderDate,
                    TotalAmount = total,
                    DiscountAmount = discount,
                    FinalAmount = final,
                    OrderStatus = string.IsNullOrWhiteSpace(status) ? "Hoàn thành" : status,
                    PaymentMethod = payment
                });
            }

            if (orders.Count == 0)
            {
                return RedirectToAction("Index", new { message = "File Excel không chứa dữ liệu hợp lệ." });
            }

            var result = await SaveOrdersToDatabase(branchId, platformId, orders);
            return RedirectToAction("Index", new { message = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error importing Sapo data");
            return RedirectToAction("Index", new { message = $"Lỗi khi xử lý file: {ex.Message}" });
        }
    }

    private async Task<(List<Platform> platforms, string? errorMessage)> GetPlatformsAsync()
    {
        var platforms = new List<Platform>();
        var connectionString = _configuration.GetConnectionString("DefaultConnection");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return (platforms, "Chuỗi kết nối chưa được cấu hình.");
        }

        var builder = new SqlConnectionStringBuilder(connectionString)
        {
            ConnectTimeout = 30,
            Encrypt = false,
            TrustServerCertificate = true
        };

        try
        {
            await using var connection = new SqlConnection(builder.ConnectionString);
            await connection.OpenAsync();

            await using var command = new SqlCommand(@"
                SELECT p.PlatformId, p.BranchId, p.PlatformName, p.AccessToken, p.RefreshToken, p.IsActive, b.BranchName
                FROM Platforms p
                LEFT JOIN Branches b ON p.BranchId = b.BranchId
                ORDER BY p.PlatformId", connection);
            
            await using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                platforms.Add(new Platform
                {
                    PlatformId = reader.GetInt32(0),
                    BranchId = reader.GetInt32(1),
                    PlatformName = reader.GetString(2),
                    AccessToken = reader.IsDBNull(3) ? null : reader.GetString(3),
                    RefreshToken = reader.IsDBNull(4) ? null : reader.GetString(4),
                    IsActive = reader.GetBoolean(5),
                    BranchName = reader.IsDBNull(6) ? null : reader.GetString(6)
                });
            }

            return (platforms, null);
        }
        catch (Exception ex)
        {
            return (platforms, $"Không thể kết nối tới database: {ex.Message}");
        }
    }

    private async Task<List<Branch>> GetBranchesAsync()
    {
        var branches = new List<Branch>();
        var connectionString = _configuration.GetConnectionString("DefaultConnection");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return branches;
        }

        var builder = new SqlConnectionStringBuilder(connectionString)
        {
            ConnectTimeout = 30,
            Encrypt = false,
            TrustServerCertificate = true
        };

        try
        {
            await using var connection = new SqlConnection(builder.ConnectionString);
            await connection.OpenAsync();

            await using var command = new SqlCommand("SELECT BranchId, BranchName FROM Branches WHERE Status = 1", connection);
            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                branches.Add(new Branch
                {
                    BranchId = reader.GetInt32(0),
                    BranchName = reader.GetString(1)
                });
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading branches");
        }

        return branches;
    }

    private async Task<string> SaveOrdersToDatabase(int branchId, int platformId, List<SapoOrder> orders)
    {
        var connectionString = _configuration.GetConnectionString("DefaultConnection");
        var builder = new SqlConnectionStringBuilder(connectionString)
        {
            ConnectTimeout = 30,
            Encrypt = false,
            TrustServerCertificate = true
        };

        var successCount = 0;
        var failCount = 0;

        await using var connection = new SqlConnection(builder.ConnectionString);
        await connection.OpenAsync();

        foreach (var order in orders)
        {
            try
            {
                await using var cmd = new SqlCommand(@"
                    INSERT INTO Orders (BranchId, PlatformId, ExternalOrderId, OrderDate, TotalAmount, DiscountAmount, FinalAmount, OrderStatus, PaymentMethod)
                    VALUES (@branchId, @platformId, @externalId, @orderDate, @total, @discount, @final, @status, @payment)", connection);

                cmd.Parameters.AddWithValue("@branchId", branchId);
                cmd.Parameters.AddWithValue("@platformId", platformId);
                cmd.Parameters.AddWithValue("@externalId", order.OrderId ?? string.Empty);
                cmd.Parameters.AddWithValue("@orderDate", order.OrderDate);
                cmd.Parameters.AddWithValue("@total", order.TotalAmount);
                cmd.Parameters.AddWithValue("@discount", order.DiscountAmount);
                cmd.Parameters.AddWithValue("@final", order.FinalAmount);
                cmd.Parameters.AddWithValue("@status", order.OrderStatus ?? "Hoàn thành");
                cmd.Parameters.AddWithValue("@payment", order.PaymentMethod ?? (object)DBNull.Value);

                await cmd.ExecuteNonQueryAsync();
                successCount++;
            }
            catch (Exception ex)
            {
                _logger.LogWarning($"Failed to insert order {order.OrderId}: {ex.Message}");
                failCount++;
            }
        }

        return $"Import thành công: {successCount} đơn hàng. Lỗi: {failCount} đơn hàng.";
    }
}
