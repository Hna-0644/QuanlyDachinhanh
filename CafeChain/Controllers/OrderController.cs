using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using CafeChain.Models;

namespace CafeChain.Controllers;

public class OrderController : Controller
{
    private readonly IConfiguration _configuration;

    public OrderController(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public async Task<IActionResult> Index()
    {
        var (orders, errorMessage) = await GetOrdersAsync();
        if (!string.IsNullOrEmpty(errorMessage))
        {
            ViewData["ErrorMessage"] = errorMessage;
        }
        return View(orders);
    }

    private async Task<(List<Order> orders, string? errorMessage)> GetOrdersAsync()
    {
        var orders = new List<Order>();
        var connectionString = _configuration.GetConnectionString("DefaultConnection");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return (orders, "Chuỗi kết nối chưa được cấu hình.");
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
                SELECT o.OrderId, o.BranchId, o.PlatformId, o.ExternalOrderId, o.OrderDate, 
                       o.TotalAmount, o.DiscountAmount, o.FinalAmount, o.OrderStatus, o.PaymentMethod,
                       b.BranchName, p.PlatformName
                FROM Orders o
                LEFT JOIN Branches b ON o.BranchId = b.BranchId
                LEFT JOIN Platforms p ON o.PlatformId = p.PlatformId
                ORDER BY o.OrderDate DESC", connection);
            
            await using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                orders.Add(new Order
                {
                    OrderId = reader.GetInt64(0),
                    BranchId = reader.GetInt32(1),
                    PlatformId = reader.GetInt32(2),
                    ExternalOrderId = reader.IsDBNull(3) ? null : reader.GetString(3),
                    OrderDate = reader.GetDateTime(4),
                    TotalAmount = reader.GetDecimal(5),
                    DiscountAmount = reader.GetDecimal(6),
                    FinalAmount = reader.GetDecimal(7),
                    OrderStatus = reader.GetString(8),
                    PaymentMethod = reader.IsDBNull(9) ? null : reader.GetString(9),
                    BranchName = reader.IsDBNull(10) ? null : reader.GetString(10),
                    PlatformName = reader.IsDBNull(11) ? null : reader.GetString(11)
                });
            }

            return (orders, null);
        }
        catch (Exception ex)
        {
            return (orders, $"Không thể kết nối tới database: {ex.Message}");
        }
    }
}
