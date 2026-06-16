using System.Data;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

var app = builder.Build();

// Initialize database from SQL script if available.
await EnsureDatabaseCreatedAsync(app);
await EnsureSampleDataAsync(app);

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();

static async Task EnsureDatabaseCreatedAsync(WebApplication app)
{
    var logger = app.Logger;
    var sqlFilePath = Path.Join(app.Environment.ContentRootPath, "..", "SQL CafeChain", "SQLFile1.sql");

    if (!File.Exists(sqlFilePath))
    {
        logger.LogWarning("SQL file not found at {SqlFilePath}", sqlFilePath);
        return;
    }

    var connectionString = app.Configuration.GetConnectionString("DefaultConnection");
    if (string.IsNullOrWhiteSpace(connectionString))
    {
        logger.LogWarning("DefaultConnection is not configured in appsettings.");
        return;
    }

    var sqlConnectionBuilder = new SqlConnectionStringBuilder(connectionString)
    {
        InitialCatalog = "master"
    };

    try
    {
        await using var connection = new SqlConnection(sqlConnectionBuilder.ConnectionString);
        await connection.OpenAsync();

        var dbName = new SqlConnectionStringBuilder(connectionString).InitialCatalog;
        if (string.IsNullOrWhiteSpace(dbName))
        {
            dbName = "CafeChain";
        }

        await using (var checkCmd = new SqlCommand("SELECT COUNT(*) FROM sys.databases WHERE name = @name", connection))
        {
            checkCmd.Parameters.AddWithValue("@name", dbName);
            var exists = (int)await checkCmd.ExecuteScalarAsync();
            if (exists > 0)
            {
                logger.LogInformation("Database {DbName} already exists, skipping initialization.", dbName);
                return;
            }
        }

        logger.LogInformation("Initializing database from SQL file: {SqlFilePath}", sqlFilePath);

        var script = await File.ReadAllTextAsync(sqlFilePath);
        var batches = Regex.Split(script, @"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase);

        foreach (var batch in batches)
        {
            var sql = batch.Trim();
            if (string.IsNullOrEmpty(sql))
            {
                continue;
            }

            await using var command = new SqlCommand(sql, connection)
            {
                CommandType = CommandType.Text,
                CommandTimeout = 120
            };

            await command.ExecuteNonQueryAsync();
        }

        logger.LogInformation("Database initialization completed successfully.");
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Database initialization failed.");
    }
}

static async Task EnsureSampleDataAsync(WebApplication app)
{
    var logger = app.Logger;
    var connectionString = app.Configuration.GetConnectionString("DefaultConnection");
    if (string.IsNullOrWhiteSpace(connectionString))
    {
        logger.LogWarning("DefaultConnection is not configured in appsettings.");
        return;
    }

    var builder = new SqlConnectionStringBuilder(connectionString)
    {
        ConnectTimeout = 30,
        Encrypt = false,
        TrustServerCertificate = true
    };

    await using var connection = new SqlConnection(builder.ConnectionString);
    await connection.OpenAsync();

    try
    {
        var dbName = new SqlConnectionStringBuilder(connectionString).InitialCatalog;
        if (string.IsNullOrWhiteSpace(dbName)) dbName = "CafeChain";

        await using var useDb = new SqlCommand($"USE [{dbName}];", connection);
        await useDb.ExecuteNonQueryAsync();

        await using var checkBranchCmd = new SqlCommand("SELECT COUNT(*) FROM Branches", connection);
        var branchCount = (int)await checkBranchCmd.ExecuteScalarAsync();
        if (branchCount > 0)
        {
            logger.LogInformation("Sample data already exists, skipping insertion.");
            return;
        }

        var insertSql = @"
INSERT INTO Branches (BranchName, Address, Phone)
VALUES
(N'Chi nhánh Quận 1', N'123 Nguyễn Huệ, Quận 1', '0901111111'),
(N'Chi nhánh Bình Thạnh', N'45 Điện Biên Phủ, Bình Thạnh', '0902222222'),
(N'Chi nhánh Gò Vấp', N'78 Quang Trung, Gò Vấp', '0903333333');

INSERT INTO Platforms (BranchId, PlatformName)
VALUES
(1, N'Sapo'),
(1, N'KiotViet'),
(2, N'Sapo'),
(3, N'KiotViet');

INSERT INTO Employees
(FullName, Phone, Email, Position, SalaryPerHour, Username, PasswordHash, Role, BranchId)
VALUES
(N'Nguyễn Văn A', '0901234567', 'a@gmail.com', N'Pha chế', 30000, 'nva', '123456', N'Nhân viên', 1),
(N'Trần Thị B', '0908888888', 'b@gmail.com', N'Thu ngân', 25000, 'ttb', '123456', N'Nhân viên', 2),
(N'Lê Văn C', '0909999999', 'c@gmail.com', N'Quản lý', 50000, 'lvc', '123456', N'Quản lý', 1);

INSERT INTO Products(ProductName, Category)
VALUES
(N'Cà phê sữa',N'Cà phê'),
(N'Trá đào',N'Trá'),
(N'Bạc xỉu',N'Cà phê'),
(N'Matcha Latte',N'Trá sữa');

INSERT INTO BranchProducts (BranchId, ProductId, SellingPrice)
VALUES
(1,1,35000),(1,2,40000),(1,3,38000),
(2,1,33000),(2,2,39000),
(3,1,34000),(3,3,36000),(3,4,45000);

INSERT INTO Ingredients (BranchId, IngredientName, Unit, CurrentQuantity, MinimumQuantity)
VALUES
(1,N'Cà phê',N'kg',20,5),(1,N'Sữa đặc',N'hộp',50,10),(1,N'Đường',N'kg',30,10),
(2,N'Cà phê',N'kg',15,5),(2,N'Sữa đặc',N'hộp',20,10),
(3,N'Cà phê',N'kg',8,5);

INSERT INTO Orders (BranchId, PlatformId, TotalAmount, DiscountAmount, FinalAmount, OrderStatus, PaymentMethod)
VALUES
(1,1,110000,10000,100000,N'Hoàn thành',N'Tiền mặt'),
(1,2,70000,0,70000,N'Hoàn thành',N'Chuyển khoản'),
(2,3,80000,5000,75000,N'Hoàn thành',N'Tiền mặt');

INSERT INTO OrderDetails (OrderId, ProductId, Quantity, UnitPrice)
VALUES
(1,1,2,35000),(1,2,1,40000),(2,1,2,35000),(3,2,2,40000);";

        await using var insertCmd = new SqlCommand(insertSql, connection);
        await insertCmd.ExecuteNonQueryAsync();

        logger.LogInformation("Sample data inserted successfully.");
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Failed to insert sample data.");
    }
}
