using System.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using CafeChain.Models;

namespace CafeChain.Controllers;

public class BranchController : Controller
{
    private readonly IConfiguration _configuration;

    public BranchController(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public async Task<IActionResult> Index(string? message = null)
    {
        var (branches, errorMessage) = await GetBranchesAsync();
        if (!string.IsNullOrEmpty(errorMessage))
        {
            ViewData["ErrorMessage"] = errorMessage;
        }

        if (!string.IsNullOrEmpty(message))
        {
            ViewData["SuccessMessage"] = message;
        }

        return View(branches);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(string branchName, string? address, string? phone)
    {
        if (string.IsNullOrWhiteSpace(branchName))
        {
            return RedirectToAction("Index", new { message = "Tên chi nhánh không được để trống." });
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

            await using var command = new SqlCommand(@"INSERT INTO Branches (BranchName, Address, Phone, Status) VALUES (@name, @address, @phone, 1)", connection);
            command.Parameters.AddWithValue("@name", branchName);
            command.Parameters.AddWithValue("@address", (object?)address ?? DBNull.Value);
            command.Parameters.AddWithValue("@phone", (object?)phone ?? DBNull.Value);

            await command.ExecuteNonQueryAsync();
            return RedirectToAction("Index", new { message = "Thêm chi nhánh thành công." });
        }
        catch (Exception ex)
        {
            return RedirectToAction("Index", new { message = $"Không thể thêm chi nhánh: {ex.Message}" });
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

            await using var command = new SqlCommand("DELETE FROM Branches WHERE BranchId = @id", connection);
            command.Parameters.AddWithValue("@id", id);
            var rowsAffected = await command.ExecuteNonQueryAsync();

            if (rowsAffected == 0)
            {
                return RedirectToAction("Index", new { message = "Chi nhánh không tồn tại hoặc đã bị xóa." });
            }

            return RedirectToAction("Index", new { message = "Xóa chi nhánh thành công." });
        }
        catch (SqlException ex) when (ex.Number == 547)
        {
            return RedirectToAction("Index", new { message = "Không thể xóa chi nhánh vì còn dữ liệu tham chiếu. Vui lòng xóa hoặc chuyển chi nhánh liên quan trước." });
        }
        catch (Exception ex)
        {
            return RedirectToAction("Index", new { message = $"Không thể xóa chi nhánh: {ex.Message}" });
        }
    }

    private async Task<(List<Branch> branches, string? errorMessage)> GetBranchesAsync()
    {
        var branches = new List<Branch>();
        var connectionString = _configuration.GetConnectionString("DefaultConnection");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return (branches, "Chuỗi kết nối chưa được cấu hình.");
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

            await using var command = new SqlCommand(@"SELECT BranchId, BranchName, Address, Phone, Status FROM Branches", connection);
            await using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                branches.Add(new Branch
                {
                    BranchId = reader.GetInt32(0),
                    BranchName = reader.GetString(1),
                    Address = reader.IsDBNull(2) ? null : reader.GetString(2),
                    Phone = reader.IsDBNull(3) ? null : reader.GetString(3),
                    Status = reader.GetBoolean(4)
                });
            }

            return (branches, null);
        }
        catch (Exception ex)
        {
            return (branches, $"Không thể kết nối tới database: {ex.Message}");
        }
    }
}
