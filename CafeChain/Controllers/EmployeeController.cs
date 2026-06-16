using System.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using CafeChain.Models;

namespace CafeChain.Controllers;

public class EmployeeController : Controller
{
    private readonly IConfiguration _configuration;

    public EmployeeController(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public async Task<IActionResult> Index(string? message = null)
    {
        var (employees, errorMessage) = await GetEmployeesAsync();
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
        return View(employees);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(string fullName, string? phone, string? email, string? position, decimal salaryPerHour, string? username, string? passwordHash, string? role, int branchId)
    {
        if (string.IsNullOrWhiteSpace(fullName) || branchId <= 0)
        {
            return RedirectToAction("Index", new { message = "Tên nhân viên và chi nhánh là bắt buộc." });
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
                INSERT INTO Employees (FullName, Phone, Email, Position, SalaryPerHour, Username, PasswordHash, Role, BranchId, Status)
                VALUES (@fullName, @phone, @email, @position, @salary, @username, @password, @role, @branchId, 1)", connection);
            command.Parameters.AddWithValue("@fullName", fullName);
            command.Parameters.AddWithValue("@phone", (object?)phone ?? DBNull.Value);
            command.Parameters.AddWithValue("@email", (object?)email ?? DBNull.Value);
            command.Parameters.AddWithValue("@position", (object?)position ?? DBNull.Value);
            command.Parameters.AddWithValue("@salary", salaryPerHour);
            command.Parameters.AddWithValue("@username", (object?)username ?? DBNull.Value);
            command.Parameters.AddWithValue("@password", (object?)passwordHash ?? DBNull.Value);
            command.Parameters.AddWithValue("@role", (object?)role ?? DBNull.Value);
            command.Parameters.AddWithValue("@branchId", branchId);

            await command.ExecuteNonQueryAsync();
            return RedirectToAction("Index", new { message = "Thêm nhân sự thành công." });
        }
        catch (Exception ex)
        {
            return RedirectToAction("Index", new { message = $"Không thể thêm nhân sự: {ex.Message}" });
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

            await using var command = new SqlCommand("DELETE FROM Employees WHERE EmployeeId = @id", connection);
            command.Parameters.AddWithValue("@id", id);
            var rowsAffected = await command.ExecuteNonQueryAsync();

            if (rowsAffected == 0)
            {
                return RedirectToAction("Index", new { message = "Nhân sự không tồn tại hoặc đã bị xóa." });
            }

            return RedirectToAction("Index", new { message = "Xóa nhân sự thành công." });
        }
        catch (Exception ex)
        {
            return RedirectToAction("Index", new { message = $"Không thể xóa nhân sự: {ex.Message}" });
        }
    }

    private async Task<(List<Employee> employees, string? errorMessage)> GetEmployeesAsync()
    {
        var employees = new List<Employee>();
        var connectionString = _configuration.GetConnectionString("DefaultConnection");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return (employees, "Chuỗi kết nối chưa được cấu hình.");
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
                SELECT e.EmployeeId, e.FullName, e.Phone, e.Email, e.Position, e.SalaryPerHour, e.Username, e.PasswordHash, e.Role, e.BranchId, e.Status, b.BranchName
                FROM Employees e
                LEFT JOIN Branches b ON e.BranchId = b.BranchId
                ORDER BY e.EmployeeId", connection);
            await using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                employees.Add(new Employee
                {
                    EmployeeId = reader.GetInt32(0),
                    FullName = reader.GetString(1),
                    Phone = reader.IsDBNull(2) ? null : reader.GetString(2),
                    Email = reader.IsDBNull(3) ? null : reader.GetString(3),
                    Position = reader.IsDBNull(4) ? null : reader.GetString(4),
                    SalaryPerHour = reader.GetDecimal(5),
                    Username = reader.IsDBNull(6) ? null : reader.GetString(6),
                    PasswordHash = reader.IsDBNull(7) ? null : reader.GetString(7),
                    Role = reader.IsDBNull(8) ? null : reader.GetString(8),
                    BranchId = reader.GetInt32(9),
                    Status = reader.GetBoolean(10),
                    BranchName = reader.IsDBNull(11) ? null : reader.GetString(11)
                });
            }

            return (employees, null);
        }
        catch (Exception ex)
        {
            return (employees, $"Không thể kết nối tới database: {ex.Message}");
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
        catch
        {
        }

        return branches;
    }
}
