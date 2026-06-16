using System.Data;
using System.IO;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using CafeChain.Models;

namespace CafeChain.Controllers;

public class ImportController : Controller
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<ImportController> _logger;

    public ImportController(IConfiguration configuration, ILogger<ImportController> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<IActionResult> Index()
    {
        var (branches, platforms) = await GetBranchesAndPlatformsAsync();
        ViewData["Branches"] = branches;
        ViewData["Platforms"] = platforms;
        return View();
    }

    [HttpPost]
    [HttpPost]
    public async Task<IActionResult> Upload(int branchId, int platformId, IFormFile file)
    {
        if (file == null || file.Length == 0)
        {
            ViewData["ErrorMessage"] = "Vui lòng chọn file Excel để upload.";
            var (branches, platforms) = await GetBranchesAndPlatformsAsync();
            ViewData["Branches"] = branches;
            ViewData["Platforms"] = platforms;
            return View("Index");
        }

        try
        {
            var orders = new List<SapoOrder>();
            
            using (var stream = new MemoryStream())
            {
                await file.CopyToAsync(stream);
                stream.Position = 0;

                using (var workbook = new XLWorkbook(stream))
                {
                    var worksheet = workbook.Worksheets.FirstOrDefault();
                    if (worksheet == null)
                    {
                        ViewData["ErrorMessage"] = "File Excel không chứa worksheet.";
                        var (b, p) = await GetBranchesAndPlatformsAsync();
                        ViewData["Branches"] = b;
                        ViewData["Platforms"] = p;
                        return View("Index");
                    }

                    var rows = worksheet.RangeUsed();
                    if (rows == null)
                    {
                        ViewData["ErrorMessage"] = "File Excel không chứa dữ liệu.";
                        var (b, p) = await GetBranchesAndPlatformsAsync();
                        ViewData["Branches"] = b;
                        ViewData["Platforms"] = p;
                        return View("Index");
                    }

                    int rowCount = rows.RowCount();
                    
                    // Duyệt từ dòng 2 (bỏ qua header)
                    for (int i = 2; i <= rowCount; i++)
                    {
                        var row = worksheet.Row(i);
                        
                        // Kiểm tra các cột cần thiết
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
                            OrderStatus = status ?? "Hoàn thành",
                            PaymentMethod = payment
                        });
                    }
                }
            }

            if (orders.Count == 0)
            {
                ViewData["ErrorMessage"] = "File Excel không chứa dữ liệu hợp lệ.";
                var (b, p) = await GetBranchesAndPlatformsAsync();
                ViewData["Branches"] = b;
                ViewData["Platforms"] = p;
                return View("Index");
            }

            // Lưu vào database
            var result = await SaveOrdersToDatabase(branchId, platformId, orders);
            
            ViewData["SuccessMessage"] = result;
            ViewData["ImportedCount"] = orders.Count;
            
            var (branches2, platforms2) = await GetBranchesAndPlatformsAsync();
            ViewData["Branches"] = branches2;
            ViewData["Platforms"] = platforms2;
            return View("Index");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error importing Sapo data");
            ViewData["ErrorMessage"] = $"Lỗi khi xử lý file: {ex.Message}";
            var (b, p) = await GetBranchesAndPlatformsAsync();
            ViewData["Branches"] = b;
            ViewData["Platforms"] = p;
            return View("Index");
        }
    }

    [HttpPost]
    public async Task<IActionResult> Import(int branchId, int platformId, IFormFile file)
    {
        if (file == null || file.Length == 0)
        {
            ViewData["ErrorMessage"] = "Vui lòng chọn file Excel để import.";
            var (branches, platforms) = await GetBranchesAndPlatformsAsync();
            ViewData["Branches"] = branches;
            ViewData["Platforms"] = platforms;
            return View("Index");
        }

        var extension = Path.GetExtension(file.FileName)?.ToLowerInvariant();
        if (extension != ".xlsx")
        {
            ViewData["ErrorMessage"] = "File không hợp lệ. Chỉ hỗ trợ định dạng .xlsx.";
            var (branches, platforms) = await GetBranchesAndPlatformsAsync();
            ViewData["Branches"] = branches;
            ViewData["Platforms"] = platforms;
            return View("Index");
        }

        try
        {
            using var workbook = new XLWorkbook(file.OpenReadStream());
            var ws = workbook.Worksheet(1);

            var revenueDate = DateTime.TryParse(ws.Cell(10, 2).GetString(), out var parsedDate)
                ? parsedDate
                : DateTime.Now;

            var revenue = new RevenueImport
            {
                BranchId = branchId > 0 ? branchId : 1,
                RevenueDate = revenueDate,
                TotalOrders = ws.Cell(10, 3).GetValue<int>(),
                TotalItems = ws.Cell(10, 5).GetValue<int>(),
                TotalAmount = ws.Cell(10, 8).GetValue<decimal>(),
                DiscountAmount = ws.Cell(10, 11).GetValue<decimal>(),
                ActualRevenue = ws.Cell(10, 19).GetValue<decimal>(),
                Source = "Sapo",
                CreatedAt = DateTime.Now
            };

            var connectionString = _configuration.GetConnectionString("DefaultConnection");
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                ViewData["ErrorMessage"] = "Chuỗi kết nối chưa được cấu hình.";
                var (branches, platforms) = await GetBranchesAndPlatformsAsync();
                ViewData["Branches"] = branches;
                ViewData["Platforms"] = platforms;
                return View("Index");
            }

            var builder = new SqlConnectionStringBuilder(connectionString)
            {
                ConnectTimeout = 30,
                Encrypt = false,
                TrustServerCertificate = true
            };

            await using var connection = new SqlConnection(builder.ConnectionString);
            await connection.OpenAsync();

            await EnsureRevenueImportsTableExistsAsync(connection);

            await using var command = new SqlCommand(@"
                INSERT INTO RevenueImports (BranchId, RevenueDate, TotalOrders, TotalItems, TotalAmount, DiscountAmount, ActualRevenue, Source, CreatedAt)
                VALUES (@branchId, @revenueDate, @totalOrders, @totalItems, @totalAmount, @discountAmount, @actualRevenue, @source, @createdAt)", connection);
            command.Parameters.AddWithValue("@branchId", revenue.BranchId);
            command.Parameters.AddWithValue("@revenueDate", revenue.RevenueDate);
            command.Parameters.AddWithValue("@totalOrders", revenue.TotalOrders);
            command.Parameters.AddWithValue("@totalItems", revenue.TotalItems);
            command.Parameters.AddWithValue("@totalAmount", revenue.TotalAmount);
            command.Parameters.AddWithValue("@discountAmount", revenue.DiscountAmount);
            command.Parameters.AddWithValue("@actualRevenue", revenue.ActualRevenue);
            command.Parameters.AddWithValue("@source", revenue.Source);
            command.Parameters.AddWithValue("@createdAt", revenue.CreatedAt);

            await command.ExecuteNonQueryAsync();

            ViewData["SuccessMessage"] = "Import doanh thu thành công.";
            var (branchesResult, platformsResult) = await GetBranchesAndPlatformsAsync();
            ViewData["Branches"] = branchesResult;
            ViewData["Platforms"] = platformsResult;
            return View("Index");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error importing revenue data");
            ViewData["ErrorMessage"] = $"Lỗi khi import doanh thu: {ex.Message}";
            var (branches, platforms) = await GetBranchesAndPlatformsAsync();
            ViewData["Branches"] = branches;
            ViewData["Platforms"] = platforms;
            return View("Index");
        }
    }

    private static async Task EnsureRevenueImportsTableExistsAsync(SqlConnection connection)
    {
        var createTableSql = @"
            IF NOT EXISTS (SELECT 1 FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[RevenueImports]') AND type in (N'U'))
            BEGIN
                CREATE TABLE dbo.RevenueImports
                (
                    RevenueImportId INT IDENTITY(1,1) PRIMARY KEY,
                    BranchId INT NOT NULL,
                    RevenueDate DATETIME2 NOT NULL,
                    TotalOrders INT NOT NULL,
                    TotalItems INT NOT NULL,
                    TotalAmount DECIMAL(18,2) NOT NULL,
                    DiscountAmount DECIMAL(18,2) NOT NULL,
                    ActualRevenue DECIMAL(18,2) NOT NULL,
                    Source NVARCHAR(100) NOT NULL,
                    CreatedAt DATETIME2 NOT NULL
                );
            END";

        await using var createCmd = new SqlCommand(createTableSql, connection);
        await createCmd.ExecuteNonQueryAsync();
    }

    private async Task<(List<Branch> branches, List<Platform> platforms)> GetBranchesAndPlatformsAsync()
    {
        var branches = new List<Branch>();
        var platforms = new List<Platform>();
        var connectionString = _configuration.GetConnectionString("DefaultConnection");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return (branches, platforms);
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

            // Get branches
            await using (var command = new SqlCommand("SELECT BranchId, BranchName FROM Branches WHERE Status = 1", connection))
            {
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

            // Get platforms
            await using (var command = new SqlCommand("SELECT PlatformId, BranchId, PlatformName FROM Platforms WHERE IsActive = 1", connection))
            {
                await using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    platforms.Add(new Platform
                    {
                        PlatformId = reader.GetInt32(0),
                        BranchId = reader.GetInt32(1),
                        PlatformName = reader.GetString(2)
                    });
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading branches and platforms");
        }

        return (branches, platforms);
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

        int successCount = 0;
        int failCount = 0;

        await using var connection = new SqlConnection(builder.ConnectionString);
        await connection.OpenAsync();

        foreach (var order in orders)
        {
            try
            {
                var cmd = new SqlCommand(@"
                    INSERT INTO Orders (BranchId, PlatformId, ExternalOrderId, OrderDate, TotalAmount, DiscountAmount, FinalAmount, OrderStatus, PaymentMethod)
                    VALUES (@branchId, @platformId, @externalId, @orderDate, @total, @discount, @final, @status, @payment)", connection);

                cmd.Parameters.AddWithValue("@branchId", branchId);
                cmd.Parameters.AddWithValue("@platformId", platformId);
                cmd.Parameters.AddWithValue("@externalId", order.OrderId ?? "");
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
