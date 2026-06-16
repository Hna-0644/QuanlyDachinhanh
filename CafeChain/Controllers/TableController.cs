using System.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using CafeChain.Models;

namespace CafeChain.Controllers;

public class TableController : Controller
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<TableController> _logger;

    public TableController(IConfiguration configuration, ILogger<TableController> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<IActionResult> Index(int? branchId, string? zone, string? message = null)
    {
        var branches = await GetBranchesAsync();
        if (!string.IsNullOrEmpty(message))
        {
            ViewData["SuccessMessage"] = message;
        }

        if (branches.Count == 0)
        {
            ViewData["ErrorMessage"] = "Chưa có chi nhánh nào. Vui lòng thêm chi nhánh trước khi quản lý bàn.";
            return View(new CafeTableIndexViewModel { Branches = branches });
        }

        var selectedBranchId = branchId.HasValue && branches.Any(b => b.BranchId == branchId.Value)
            ? branchId.Value
            : branches.First().BranchId;

        var selectedZone = string.IsNullOrWhiteSpace(zone) ? "A" : zone.ToUpperInvariant();
        var validZones = new[] { "A", "B", "HL1", "HL2", "TRA" };
        if (!validZones.Contains(selectedZone))
        {
            selectedZone = "A";
        }

        var tables = await GetTablesAsync(selectedBranchId);
        if (tables.Count == 0)
        {
            await EnsureDefaultTablesForBranchAsync(selectedBranchId);
            tables = await GetTablesAsync(selectedBranchId);
        }

        var model = new CafeTableIndexViewModel
        {
            Branches = branches,
            SelectedBranchId = selectedBranchId,
            SelectedZone = selectedZone,
            Tables = tables,
            Zones = BuildZoneGroups(tables)
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(int branchId, string zone, int capacity = 4)
    {
        var branches = await GetBranchesAsync();
        if (!branches.Any(b => b.BranchId == branchId))
        {
            return RedirectToAction("Index", new { message = "Chi nhánh không hợp lệ." });
        }

        if (string.IsNullOrWhiteSpace(zone))
        {
            return RedirectToAction("Index", new { branchId, message = "Vui lòng chọn khu vực." });
        }

        var tables = await GetTablesAsync(branchId);
        var tableName = GetNextTableName(zone, tables);

        var connectionString = _configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return RedirectToAction("Index", new { branchId, message = "Chuỗi kết nối chưa được cấu hình." });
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
                INSERT INTO CafeTables (BranchId, TableName, Capacity, Status)
                VALUES (@branchId, @tableName, @capacity, N'Trống')", connection);
            command.Parameters.AddWithValue("@branchId", branchId);
            command.Parameters.AddWithValue("@tableName", tableName);
            command.Parameters.AddWithValue("@capacity", capacity);

            await command.ExecuteNonQueryAsync();
            return RedirectToAction("Index", new { branchId, message = $"Đã tạo bàn {tableName} cho khu {zone}." });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Không thể tạo bàn mới.");
            return RedirectToAction("Index", new { branchId, message = $"Không thể tạo bàn: {ex.Message}" });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, int branchId)
    {
        var connectionString = _configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return RedirectToAction("Index", new { branchId, message = "Chuỗi kết nối chưa được cấu hình." });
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

            await using var command = new SqlCommand("DELETE FROM CafeTables WHERE TableId = @id", connection);
            command.Parameters.AddWithValue("@id", id);
            var rowsAffected = await command.ExecuteNonQueryAsync();
            if (rowsAffected == 0)
            {
                return RedirectToAction("Index", new { branchId, message = "Bàn không tồn tại hoặc đã bị xóa." });
            }

            return RedirectToAction("Index", new { branchId, message = "Xóa bàn thành công." });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Không thể xóa bàn.");
            return RedirectToAction("Index", new { branchId, message = $"Không thể xóa bàn: {ex.Message}" });
        }
    }

    private async Task EnsureDefaultTablesForBranchAsync(int branchId)
    {
        var connectionString = _configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return;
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

            await using var checkCmd = new SqlCommand("SELECT COUNT(*) FROM CafeTables WHERE BranchId = @branchId", connection);
            checkCmd.Parameters.AddWithValue("@branchId", branchId);
            var scalarResult = await checkCmd.ExecuteScalarAsync();
            var count = scalarResult is int intValue ? intValue : Convert.ToInt32(scalarResult ?? 0);
            if (count > 0)
            {
                return;
            }

            var defaultTables = new List<(string Name, int Capacity)>(50);
            defaultTables.AddRange(Enumerable.Range(1, 24).Select(i => ($"A{i}", 4)));
            defaultTables.AddRange(Enumerable.Range(1, 24).Select(i => ($"B{i}", 4)));
            defaultTables.AddRange(Enumerable.Range(1, 15).Select(i => ($"HL1-{i}", 4)));
            defaultTables.AddRange(Enumerable.Range(1, 15).Select(i => ($"HL2-{i}", 4)));
            defaultTables.AddRange(Enumerable.Range(1, 2).Select(i => ($"TRA{i}", 2)));

            await using var transaction = await connection.BeginTransactionAsync();
            await using var insertCommand = new SqlCommand(@"
                INSERT INTO CafeTables (BranchId, TableName, Capacity, Status)
                VALUES (@branchId, @tableName, @capacity, N'Trống')", connection, (SqlTransaction)transaction);
            insertCommand.Parameters.Add("@branchId", SqlDbType.Int);
            insertCommand.Parameters.Add("@tableName", SqlDbType.NVarChar, 50);
            insertCommand.Parameters.Add("@capacity", SqlDbType.Int);
            insertCommand.Parameters["@branchId"].Value = branchId;

            foreach (var entry in defaultTables)
            {
                insertCommand.Parameters["@tableName"].Value = entry.Name;
                insertCommand.Parameters["@capacity"].Value = entry.Capacity;
                await insertCommand.ExecuteNonQueryAsync();
            }

            await transaction.CommitAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Không thể tạo dữ liệu bàn mặc định.");
        }
    }

    private Dictionary<string, List<CafeTable>> BuildZoneGroups(List<CafeTable> tables)
    {
        var groups = new Dictionary<string, Func<CafeTable, bool>>
        {
            ["A"] = t => t.TableName.StartsWith("A", StringComparison.OrdinalIgnoreCase),
            ["B"] = t => t.TableName.StartsWith("B", StringComparison.OrdinalIgnoreCase),
            ["HL1"] = t => t.TableName.StartsWith("HL1", StringComparison.OrdinalIgnoreCase),
            ["HL2"] = t => t.TableName.StartsWith("HL2", StringComparison.OrdinalIgnoreCase),
            ["TRA"] = t => t.TableName.StartsWith("TRA", StringComparison.OrdinalIgnoreCase)
        };

        var result = new Dictionary<string, List<CafeTable>>();
        var matchedTableIds = new HashSet<int>();

        foreach (var zone in groups)
        {
            var zoneTables = tables.Where(zone.Value).OrderBy(t => t.TableName).ToList();
            result[zone.Key] = zoneTables;
            foreach (var table in zoneTables)
            {
                matchedTableIds.Add(table.TableId);
            }
        }

        var other = tables.Where(t => !matchedTableIds.Contains(t.TableId)).OrderBy(t => t.TableName).ToList();
        if (other.Count > 0)
        {
            result["Khác"] = other;
        }

        return result;
    }

    private async Task<List<CafeTable>> GetTablesAsync(int branchId)
    {
        var tables = new List<CafeTable>();
        var connectionString = _configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return tables;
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
                SELECT c.TableId, c.BranchId, c.TableName, c.Capacity, c.Status, b.BranchName
                FROM CafeTables c
                LEFT JOIN Branches b ON c.BranchId = b.BranchId
                WHERE c.BranchId = @branchId
                ORDER BY c.TableName", connection);
            command.Parameters.AddWithValue("@branchId", branchId);

            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                tables.Add(new CafeTable
                {
                    TableId = reader.GetInt32(0),
                    BranchId = reader.GetInt32(1),
                    TableName = reader.GetString(2),
                    Capacity = reader.IsDBNull(3) ? null : reader.GetInt32(3),
                    Status = reader.IsDBNull(4) ? string.Empty : reader.GetString(4),
                    BranchName = reader.IsDBNull(5) ? null : reader.GetString(5)
                });
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Không thể lấy danh sách bàn.");
        }

        return tables;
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
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Không thể lấy danh sách chi nhánh.");
        }

        return branches;
    }

    private string GetNextTableName(string zone, List<CafeTable> tables)
    {
        var prefix = zone switch
        {
            "A" => "A",
            "B" => "B",
            "HL1" => "HL1-",
            "HL2" => "HL2-",
            "TRA" => "TRA",
            _ => zone
        };

        var existingNumbers = tables
            .Where(t => t.TableName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            .Select(t => t.TableName[prefix.Length..])
            .Select(value => int.TryParse(value, out var number) ? number : 0)
            .Where(n => n > 0)
            .OrderBy(n => n)
            .ToList();

        var next = 1;
        foreach (var number in existingNumbers)
        {
            if (number == next)
            {
                next++;
            }
        }

        return prefix.EndsWith("-") ? $"{prefix}{next}" : $"{prefix}{next}";
    }
}
