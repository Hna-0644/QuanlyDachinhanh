-- ==========================================
-- CafeChain V2 - CreateDatabase.sql
-- SQL Server
-- ==========================================
IF DB_ID('CafeChain') IS NOT NULL
BEGIN
ALTER DATABASE CafeChain SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
DROP DATABASE CafeChain;
END
GO

CREATE DATABASE CafeChain;
GO
USE CafeChain;
GO

/* ==========================================

1. CHI NHÁNH
   ========================================== */

CREATE TABLE Branches
(
BranchId INT PRIMARY KEY IDENTITY(1,1),
BranchName NVARCHAR(100) NOT NULL,
Address NVARCHAR(255),
Phone VARCHAR(20),
Status BIT NOT NULL DEFAULT 1
);
GO

/* ==========================================
2. NỀN TẢNG BÁN HÀNG
========================================== */

CREATE TABLE Platforms
(
PlatformId INT PRIMARY KEY IDENTITY(1,1),

BranchId INT NOT NULL,

PlatformName NVARCHAR(50) NOT NULL,

AccessToken NVARCHAR(MAX),

RefreshToken NVARCHAR(MAX),

IsActive BIT NOT NULL DEFAULT 1,

CONSTRAINT FK_Platforms_Branches
    FOREIGN KEY (BranchId)
    REFERENCES Branches(BranchId)
);
GO

/* ==========================================
3. NHÂN VIÊN
========================================== */

CREATE TABLE Employees
(
EmployeeId INT PRIMARY KEY IDENTITY(1,1),
FullName NVARCHAR(100) NOT NULL,
Phone VARCHAR(20),
Email VARCHAR(100),
Position NVARCHAR(50),
SalaryPerHour DECIMAL(18,2),
Username VARCHAR(50),
PasswordHash NVARCHAR(255),
Role NVARCHAR(50),
BranchId INT NOT NULL,
Status BIT NOT NULL DEFAULT 1,
CONSTRAINT UQ_Employees_Username
    UNIQUE (Username),
CONSTRAINT FK_Employees_Branches
    FOREIGN KEY (BranchId)
    REFERENCES Branches(BranchId)
);
GO

/* ==========================================
4. LỊCH LÀM
========================================== */

CREATE TABLE WorkSchedules
(
ScheduleId INT PRIMARY KEY IDENTITY(1,1),
EmployeeId INT NOT NULL,
WorkDate DATE NOT NULL,
StartTime TIME NOT NULL,
EndTime TIME NOT NULL,
Status NVARCHAR(50),

CONSTRAINT FK_WorkSchedules_Employees
    FOREIGN KEY (EmployeeId)
    REFERENCES Employees(EmployeeId)
);
GO

/* ==========================================
5. LỊCH BẬN
========================================== */

CREATE TABLE BusySchedules
(
BusyId INT PRIMARY KEY IDENTITY(1,1),
EmployeeId INT NOT NULL,
BusyDate DATE NOT NULL,
Reason NVARCHAR(255),
Status NVARCHAR(50),
CONSTRAINT FK_BusySchedules_Employees
    FOREIGN KEY (EmployeeId)
    REFERENCES Employees(EmployeeId)
);
GO

/* ==========================================
6. CHẤM CÔNG
========================================== */

CREATE TABLE Attendances
(
AttendanceId INT PRIMARY KEY IDENTITY(1,1),
EmployeeId INT NOT NULL,
CheckInTime DATETIME,
CheckOutTime DATETIME,
CONSTRAINT FK_Attendances_Employees
    FOREIGN KEY (EmployeeId)
    REFERENCES Employees(EmployeeId)
);
GO

/* ==========================================
7. SẢN PHẨM CHUẨN TOÀN HỆ THỐNG
========================================== */

CREATE TABLE Products
(
ProductId INT PRIMARY KEY IDENTITY(1,1),
ProductName NVARCHAR(100) NOT NULL,
Category NVARCHAR(50),
Status BIT NOT NULL DEFAULT 1
);
GO

/* ==========================================
8. MENU THEO CHI NHÁNH
========================================== */

CREATE TABLE BranchProducts
(
BranchProductId INT PRIMARY KEY IDENTITY(1,1),
BranchId INT NOT NULL,
ProductId INT NOT NULL,
SellingPrice DECIMAL(18,2) NOT NULL,
IsAvailable BIT NOT NULL DEFAULT 1,
CONSTRAINT UQ_BranchProducts
    UNIQUE (BranchId, ProductId),
CONSTRAINT FK_BranchProducts_Branches
    FOREIGN KEY (BranchId)
    REFERENCES Branches(BranchId),
CONSTRAINT FK_BranchProducts_Products
    FOREIGN KEY (ProductId)
    REFERENCES Products(ProductId)
);
GO

/* ==========================================
9. NGUYÊN LIỆU THEO CHI NHÁNH
========================================== */

CREATE TABLE Ingredients
(
IngredientId INT PRIMARY KEY IDENTITY(1,1),
BranchId INT NOT NULL,
IngredientName NVARCHAR(100) NOT NULL,
Unit NVARCHAR(20) NOT NULL,
CurrentQuantity DECIMAL(18,2) NOT NULL DEFAULT 0,
MinimumQuantity DECIMAL(18,2) NOT NULL DEFAULT 0,
Status BIT NOT NULL DEFAULT 1,
CONSTRAINT FK_Ingredients_Branches
    FOREIGN KEY (BranchId)
    REFERENCES Branches(BranchId)
);
GO

/* ==========================================
10. CÔNG THỨC PHA CHẾ
========================================== */

CREATE TABLE Recipes
(
RecipeId INT PRIMARY KEY IDENTITY(1,1),
ProductId INT NOT NULL,
IngredientName NVARCHAR(100) NOT NULL,
Quantity DECIMAL(18,2) NOT NULL,
Unit NVARCHAR(20) NOT NULL,
CONSTRAINT FK_Recipes_Products
    FOREIGN KEY (ProductId)
    REFERENCES Products(ProductId)
);
GO

/* ==========================================
11. NHÀ CUNG CẤP
========================================== */
CREATE TABLE Suppliers
(
SupplierId INT PRIMARY KEY IDENTITY(1,1),
SupplierName NVARCHAR(100) NOT NULL,
Phone VARCHAR(20),
Address NVARCHAR(255),
Email VARCHAR(100),
Status BIT NOT NULL DEFAULT 1
);
GO

/* ==========================================
12. NHẬP KHO
========================================== */
CREATE TABLE StockIns
(
StockInId INT PRIMARY KEY IDENTITY(1,1),
BranchId INT NOT NULL,
IngredientId INT NOT NULL,
SupplierId INT,
Quantity DECIMAL(18,2) NOT NULL,
UnitPrice DECIMAL(18,2) NOT NULL,
ImportDate DATETIME NOT NULL DEFAULT GETDATE(),
Note NVARCHAR(255),
CONSTRAINT FK_StockIns_Branches
    FOREIGN KEY (BranchId)
    REFERENCES Branches(BranchId),
CONSTRAINT FK_StockIns_Ingredients
    FOREIGN KEY (IngredientId)
    REFERENCES Ingredients(IngredientId),
CONSTRAINT FK_StockIns_Suppliers
    FOREIGN KEY (SupplierId)
    REFERENCES Suppliers(SupplierId)
);
GO

/* ==========================================
13. XUẤT KHO
========================================== */

CREATE TABLE StockOuts
(
StockOutId INT PRIMARY KEY IDENTITY(1,1),
BranchId INT NOT NULL,
IngredientId INT NOT NULL,
Quantity DECIMAL(18,2) NOT NULL,
ExportDate DATETIME NOT NULL DEFAULT GETDATE(),
Reason NVARCHAR(255),
CONSTRAINT FK_StockOuts_Branches
    FOREIGN KEY (BranchId)
    REFERENCES Branches(BranchId),
CONSTRAINT FK_StockOuts_Ingredients
    FOREIGN KEY (IngredientId)
    REFERENCES Ingredients(IngredientId)
);
GO
/* ==========================================
   14. ĐƠN HÀNG
========================================== */

CREATE TABLE Orders
(
    OrderId BIGINT PRIMARY KEY IDENTITY(1,1),
    BranchId INT NOT NULL,
    PlatformId INT NOT NULL,
    ExternalOrderId NVARCHAR(100),
    OrderDate DATETIME NOT NULL DEFAULT GETDATE(),
    TotalAmount DECIMAL(18,2) NOT NULL DEFAULT 0,
    DiscountAmount DECIMAL(18,2) NOT NULL DEFAULT 0,
    FinalAmount DECIMAL(18,2) NOT NULL DEFAULT 0,
    OrderStatus NVARCHAR(50) NOT NULL DEFAULT N'Hoàn thành',
    PaymentMethod NVARCHAR(50),
    CreatedAt DATETIME NOT NULL DEFAULT GETDATE(),
    CONSTRAINT FK_Orders_Branches
        FOREIGN KEY (BranchId)
        REFERENCES Branches(BranchId),
    CONSTRAINT FK_Orders_Platforms
        FOREIGN KEY (PlatformId)
        REFERENCES Platforms(PlatformId)
);
GO
/* ==========================================
   15. CHI TIẾT ĐƠN HÀNG
========================================== */

CREATE TABLE OrderDetails
(
    OrderDetailId BIGINT PRIMARY KEY IDENTITY(1,1),
    OrderId BIGINT NOT NULL,
    ProductId INT NOT NULL,
    Quantity INT NOT NULL,
    UnitPrice DECIMAL(18,2) NOT NULL,
    TotalPrice AS (Quantity * UnitPrice),
    CONSTRAINT FK_OrderDetails_Orders
        FOREIGN KEY (OrderId)
        REFERENCES Orders(OrderId),
    CONSTRAINT FK_OrderDetails_Products
        FOREIGN KEY (ProductId)
        REFERENCES Products(ProductId)
);
GO
/* ==========================================
   16. NHẬT KÝ ĐỒNG BỘ DỮ LIỆU
========================================== */

CREATE TABLE SyncLogs
(
    SyncId INT PRIMARY KEY IDENTITY(1,1),
    BranchId INT NOT NULL,
    PlatformId INT NOT NULL,
    SyncType NVARCHAR(50),
    SyncTime DATETIME NOT NULL DEFAULT GETDATE(),
    Status NVARCHAR(50),
    Message NVARCHAR(500),
    CONSTRAINT FK_SyncLogs_Branches
        FOREIGN KEY (BranchId)
        REFERENCES Branches(BranchId),
    CONSTRAINT FK_SyncLogs_Platforms
        FOREIGN KEY (PlatformId)
        REFERENCES Platforms(PlatformId)
);
GO
/* ==========================================
   DỮ LIỆU MẪU - CHI NHÁNH
========================================== */

INSERT INTO Branches (BranchName, Address, Phone)
VALUES
(N'Chi nhánh Quận 1', N'123 Nguyễn Huệ, Quận 1', '0901111111'),
(N'Chi nhánh Bình Thạnh', N'45 Điện Biên Phủ, Bình Thạnh', '0902222222'),
(N'Chi nhánh Gò Vấp', N'78 Quang Trung, Gò Vấp', '0903333333');


/* ==========================================
   NỀN TẢNG BÁN HÀNG
========================================== */

INSERT INTO Platforms (BranchId, PlatformName)
VALUES
(1, N'Sapo'),
(1, N'KiotViet'),
(2, N'Sapo'),
(3, N'KiotViet');


/* ==========================================
   NHÂN VIÊN
========================================== */

INSERT INTO Employees
(
    FullName,
    Phone,
    Email,
    Position,
    SalaryPerHour,
    Username,
    PasswordHash,
    Role,
    BranchId
)
VALUES
(N'Nguyễn Văn A', '0901234567', 'a@gmail.com',
 N'Pha chế', 30000, 'nva', '123456',
 N'Nhân viên', 1),

(N'Trần Thị B', '0908888888', 'b@gmail.com',
 N'Thu ngân', 25000, 'ttb', '123456',
 N'Nhân viên', 2),

(N'Lê Văn C', '0909999999', 'c@gmail.com',
 N'Quản lý', 50000, 'lvc', '123456',
 N'Quản lý', 1);


/* ==========================================
   LỊCH LÀM
========================================== */

INSERT INTO WorkSchedules
(EmployeeId, WorkDate, StartTime, EndTime, Status)
VALUES
(1,'2026-06-13','07:00','12:00',N'Đã phân ca'),
(2,'2026-06-13','13:00','18:00',N'Đã phân ca'),
(3,'2026-06-13','08:00','17:00',N'Đã phân ca');


/* ==========================================
   LỊCH BẬN
========================================== */

INSERT INTO BusySchedules
(EmployeeId, BusyDate, Reason, Status)
VALUES
(2,'2026-06-15',N'Thi cuối kỳ',N'Đã duyệt');


/* ==========================================
   CHẤM CÔNG
========================================== */

INSERT INTO Attendances
(EmployeeId, CheckInTime, CheckOutTime)
VALUES
(1,'2026-06-13 07:00','2026-06-13 12:00'),
(2,'2026-06-13 13:00','2026-06-13 18:00');


/* ==========================================
   MENU CHUẨN
========================================== */

INSERT INTO Products(ProductName, Category)
VALUES
(N'Cà phê sữa',N'Cà phê'),
(N'Trà đào',N'Trà'),
(N'Bạc xỉu',N'Cà phê'),
(N'Matcha Latte',N'Trà sữa');


/* ==========================================
   MENU THEO CHI NHÁNH
========================================== */

INSERT INTO BranchProducts
(BranchId, ProductId, SellingPrice)
VALUES
(1,1,35000),
(1,2,40000),
(1,3,38000),

(2,1,33000),
(2,2,39000),

(3,1,34000),
(3,3,36000),
(3,4,45000);


/* ==========================================
   NHÀ CUNG CẤP
========================================== */

INSERT INTO Suppliers
(SupplierName, Phone, Address)
VALUES
(N'Vinamilk','0281234567',N'TP.HCM'),
(N'Highlands Supplier','0288888888',N'Bình Dương');


/* ==========================================
   NGUYÊN LIỆU
========================================== */

INSERT INTO Ingredients
(
    BranchId,
    IngredientName,
    Unit,
    CurrentQuantity,
    MinimumQuantity
)
VALUES
(1,N'Cà phê',N'kg',20,5),
(1,N'Sữa đặc',N'hộp',50,10),
(1,N'Đường',N'kg',30,10),

(2,N'Cà phê',N'kg',15,5),
(2,N'Sữa đặc',N'hộp',20,10),

(3,N'Cà phê',N'kg',8,5);


/* ==========================================
   CÔNG THỨC PHA CHẾ
========================================== */

INSERT INTO Recipes
(ProductId, IngredientName, Quantity, Unit)
VALUES
(1,N'Cà phê',20,N'g'),
(1,N'Sữa đặc',30,N'ml'),

(2,N'Trà đào',25,N'g'),

(3,N'Cà phê',15,N'g'),
(3,N'Sữa đặc',40,N'ml');


/* ==========================================
   NHẬP KHO
========================================== */

INSERT INTO StockIns
(
    BranchId,
    IngredientId,
    SupplierId,
    Quantity,
    UnitPrice,
    Note
)
VALUES
(1,1,2,10,250000,N'Nhập cà phê'),
(1,2,1,20,25000,N'Nhập sữa'),
(2,4,2,5,250000,N'Nhập cà phê');


/* ==========================================
   XUẤT KHO
========================================== */

INSERT INTO StockOuts
(
    BranchId,
    IngredientId,
    Quantity,
    Reason
)
VALUES
(1,2,2,N'Hư hỏng');


/* ==========================================
   ĐƠN HÀNG
========================================== */

INSERT INTO Orders
(
    BranchId,
    PlatformId,
    TotalAmount,
    DiscountAmount,
    FinalAmount,
    OrderStatus,
    PaymentMethod
)
VALUES
(1,1,110000,10000,100000,N'Hoàn thành',N'Tiền mặt'),

(1,2,70000,0,70000,N'Hoàn thành',N'Chuyển khoản'),

(2,3,80000,5000,75000,N'Hoàn thành',N'Tiền mặt');


/* ==========================================
   CHI TIẾT ĐƠN HÀNG
========================================== */

INSERT INTO OrderDetails
(OrderId, ProductId, Quantity, UnitPrice)
VALUES
(1,1,2,35000),
(1,2,1,40000),

(2,1,2,35000),

(3,2,2,40000);


/* ==========================================
   LOG ĐỒNG BỘ
========================================== */

INSERT INTO SyncLogs
(
    BranchId,
    PlatformId,
    SyncType,
    Status,
    Message
)
VALUES
(1,1,N'Orders',N'Success',N'Đồng bộ thành công'),

(1,2,N'Orders',N'Success',N'Đồng bộ thành công'),

(2,3,N'Orders',N'Failed',N'Hết hạn Access Token');
/* ==========================================
    VIEWS & STORED PROCEDURES
========================================== */
-------------------------------------------------
-- 1. VIEW DOANH THU THEO CHI NHÁNH
-------------------------------------------------

CREATE VIEW vw_RevenueByBranch
AS
SELECT
    b.BranchId,
    b.BranchName,
    COUNT(o.OrderId) AS TotalOrders,
    ISNULL(SUM(o.FinalAmount), 0) AS Revenue
FROM Branches b
LEFT JOIN Orders o
    ON b.BranchId = o.BranchId
    AND o.OrderStatus = N'Hoàn thành'
GROUP BY
    b.BranchId,
    b.BranchName;
GO


-------------------------------------------------
-- 2. VIEW DOANH THU THEO NỀN TẢNG
-------------------------------------------------

CREATE VIEW vw_RevenueByPlatform
AS
SELECT
    p.PlatformName,
    COUNT(o.OrderId) AS TotalOrders,
    ISNULL(SUM(o.FinalAmount), 0) AS Revenue
FROM Platforms p
LEFT JOIN Orders o
    ON p.PlatformId = o.PlatformId
    AND o.OrderStatus = N'Hoàn thành'
GROUP BY
    p.PlatformName;
GO


-------------------------------------------------
-- 3. VIEW TỔNG GIỜ LÀM NHÂN VIÊN
-------------------------------------------------

CREATE VIEW vw_EmployeeWorkingHours
AS
SELECT
    e.EmployeeId,
    e.FullName,
    ISNULL(
        SUM(
            DATEDIFF(
                MINUTE,
                a.CheckInTime,
                a.CheckOutTime
            )
        ) / 60.0,
        0
    ) AS TotalHours
FROM Employees e
LEFT JOIN Attendances a
    ON e.EmployeeId = a.EmployeeId
GROUP BY
    e.EmployeeId,
    e.FullName;
GO


-------------------------------------------------
-- 4. VIEW NGUYÊN LIỆU SẮP HẾT
-------------------------------------------------

CREATE VIEW vw_LowStockIngredients
AS
SELECT
    b.BranchName,
    i.IngredientId,
    i.IngredientName,
    i.CurrentQuantity,
    i.MinimumQuantity,
    i.Unit
FROM Ingredients i
JOIN Branches b
    ON i.BranchId = b.BranchId
WHERE i.CurrentQuantity <= i.MinimumQuantity;
GO


-------------------------------------------------
-- 5. PROCEDURE NHẬP KHO
-------------------------------------------------

CREATE PROCEDURE sp_StockIn
(
    @BranchId INT,
    @IngredientId INT,
    @SupplierId INT,
    @Quantity DECIMAL(18,2),
    @UnitPrice DECIMAL(18,2),
    @Note NVARCHAR(255)
)
AS
BEGIN

    SET NOCOUNT ON;

    INSERT INTO StockIns
    (
        BranchId,
        IngredientId,
        SupplierId,
        Quantity,
        UnitPrice,
        Note
    )
    VALUES
    (
        @BranchId,
        @IngredientId,
        @SupplierId,
        @Quantity,
        @UnitPrice,
        @Note
    );

    UPDATE Ingredients
    SET CurrentQuantity =
        CurrentQuantity + @Quantity
    WHERE IngredientId = @IngredientId;

END;
GO


-------------------------------------------------
-- 6. PROCEDURE XUẤT KHO
-------------------------------------------------

CREATE PROCEDURE sp_StockOut
(
    @BranchId INT,
    @IngredientId INT,
    @Quantity DECIMAL(18,2),
    @Reason NVARCHAR(255)
)
AS
BEGIN

    SET NOCOUNT ON;

    DECLARE @CurrentQuantity DECIMAL(18,2);

    SELECT @CurrentQuantity =
        CurrentQuantity
    FROM Ingredients
    WHERE IngredientId = @IngredientId;

    IF @CurrentQuantity < @Quantity
    BEGIN
        RAISERROR(
            N'Số lượng tồn kho không đủ.',
            16,
            1
        );
        RETURN;
    END;

    INSERT INTO StockOuts
    (
        BranchId,
        IngredientId,
        Quantity,
        Reason
    )
    VALUES
    (
        @BranchId,
        @IngredientId,
        @Quantity,
        @Reason
    );

    UPDATE Ingredients
    SET CurrentQuantity =
        CurrentQuantity - @Quantity
    WHERE IngredientId = @IngredientId;

END;
GO


-------------------------------------------------
-- 7. PROCEDURE TẠO ĐƠN HÀNG
-------------------------------------------------

CREATE PROCEDURE sp_CreateOrder
(
    @BranchId INT,
    @PlatformId INT,
    @TotalAmount DECIMAL(18,2),
    @DiscountAmount DECIMAL(18,2),
    @FinalAmount DECIMAL(18,2),
    @PaymentMethod NVARCHAR(50)
)
AS
BEGIN

    SET NOCOUNT ON;

    INSERT INTO Orders
    (
        BranchId,
        PlatformId,
        TotalAmount,
        DiscountAmount,
        FinalAmount,
        OrderStatus,
        PaymentMethod
    )
    VALUES
    (
        @BranchId,
        @PlatformId,
        @TotalAmount,
        @DiscountAmount,
        @FinalAmount,
        N'Hoàn thành',
        @PaymentMethod
    );

    SELECT
        SCOPE_IDENTITY() AS OrderId;

END;
GO


/* ==========================================
   CÂU LỆNH KIỂM TRA VIEW
========================================== */

-------------------------------------------------
-- Doanh thu theo chi nhánh
-------------------------------------------------

SELECT *
FROM vw_RevenueByBranch;


-------------------------------------------------
-- Doanh thu theo nền tảng
-------------------------------------------------

SELECT *
FROM vw_RevenueByPlatform;


-------------------------------------------------
-- Tổng giờ làm nhân viên
-------------------------------------------------

SELECT *
FROM vw_EmployeeWorkingHours;


-------------------------------------------------
-- Nguyên liệu sắp hết
-------------------------------------------------

SELECT *
FROM vw_LowStockIngredients;


/* ==========================================
   VÍ DỤ SỬ DỤNG STORED PROCEDURE
========================================== */

-------------------------------------------------
-- Nhập thêm 5kg cà phê cho chi nhánh 1
-------------------------------------------------

EXEC sp_StockIn
    @BranchId = 1,
    @IngredientId = 1,
    @SupplierId = 2,
    @Quantity = 5,
    @UnitPrice = 250000,
    @Note = N'Nhập thêm cà phê';


-------------------------------------------------
-- Xuất 2 hộp sữa bị hỏng
-------------------------------------------------

EXEC sp_StockOut
    @BranchId = 1,
    @IngredientId = 2,
    @Quantity = 2,
    @Reason = N'Hư hỏng';


-------------------------------------------------
-- Tạo đơn hàng mới
-------------------------------------------------

EXEC sp_CreateOrder
    @BranchId = 1,
    @PlatformId = 1,
    @TotalAmount = 120000,
    @DiscountAmount = 10000,
    @FinalAmount = 110000,
    @PaymentMethod = N'Tiền mặt';

    --Quản lí bàn
    CREATE TABLE CafeTables
(
    TableId INT PRIMARY KEY IDENTITY(1,1),

    BranchId INT NOT NULL,

    TableName NVARCHAR(50) NOT NULL,

    Capacity INT,

    Status NVARCHAR(50) DEFAULT N'Trống',

    FOREIGN KEY (BranchId)
    REFERENCES Branches(BranchId)
);

--Quản lí ca làm
CREATE TABLE Shifts
(
    ShiftId INT PRIMARY KEY IDENTITY(1,1),

    ShiftName NVARCHAR(50),

    StartTime TIME,

    EndTime TIME
);
--DL mẫu cho bảng Shifts
INSERT INTO Shifts
VALUES
(N'Ca sáng','07:00','12:00'),

(N'Ca chiều','12:00','17:00'),

(N'Ca tối','17:00','22:00');

-- Liên kết lịch làm
ALTER TABLE WorkSchedules
ADD ShiftId INT;

ALTER TABLE WorkSchedules
ADD CONSTRAINT FK_WorkSchedules_Shifts
FOREIGN KEY (ShiftId)
REFERENCES Shifts(ShiftId);

--Quản lí lương
CREATE TABLE Payrolls
(
    PayrollId INT PRIMARY KEY IDENTITY(1,1),

    EmployeeId INT NOT NULL,

    PayrollMonth INT,

    PayrollYear INT,

    TotalHours DECIMAL(10,2),

    OvertimeHours DECIMAL(10,2),

    Bonus DECIMAL(18,2),

    Penalty DECIMAL(18,2),

    TotalSalary DECIMAL(18,2),

    Status NVARCHAR(50),

    FOREIGN KEY (EmployeeId)
    REFERENCES Employees(EmployeeId)
);
--Procedure tính luong
EXEC sp_CalculatePayroll
    @Month = 6,
    @Year = 2026;

    --Phân quyền người dùng
    CREATE TABLE Roles
(
    RoleId INT PRIMARY KEY IDENTITY(1,1),

    RoleName NVARCHAR(50)
);
GO

CREATE TABLE Permissions
(
    PermissionId INT PRIMARY KEY IDENTITY(1,1),

    PermissionName NVARCHAR(100)
);
GO
CREATE TABLE RolePermissions
(
    RoleId INT,

    PermissionId INT,

    PRIMARY KEY(RoleId, PermissionId),

    FOREIGN KEY (RoleId)
    REFERENCES Roles(RoleId),

    FOREIGN KEY (PermissionId)
    REFERENCES Permissions(PermissionId)
);
--Bàn 
CREATE TABLE Areas
(
    AreaId INT PRIMARY KEY IDENTITY(1,1),

    AreaName NVARCHAR(50) NOT NULL,

    BranchId INT NOT NULL,

    Status BIT DEFAULT 1,

    FOREIGN KEY (BranchId)
    REFERENCES Branches(BranchId)
);

CREATE TABLE CafeTables
(
    TableId INT PRIMARY KEY IDENTITY(1,1),

    AreaId INT NOT NULL,

    TableName NVARCHAR(50) NOT NULL,

    Capacity INT DEFAULT 4,

    Status NVARCHAR(50) DEFAULT N'Trống',

    FOREIGN KEY (AreaId)
    REFERENCES Areas(AreaId)
);


CREATE TABLE RevenueImports
(
    RevenueImportId INT PRIMARY KEY IDENTITY(1,1),

    BranchId INT,

    RevenueDate DATE,

    TotalOrders INT,

    TotalItems INT,

    TotalAmount DECIMAL(18,2),

    DiscountAmount DECIMAL(18,2),

    ActualRevenue DECIMAL(18,2),

    ImportedBy NVARCHAR(100),

    ImportTime DATETIME DEFAULT GETDATE(),

    Source NVARCHAR(50)
);

INSERT INTO RevenueImports
(
    BranchId,
    RevenueDate,
    TotalOrders,
    TotalItems,
    TotalAmount,
    DiscountAmount,
    ActualRevenue,
    ImportedBy,
    Source
)
VALUES
(
    1,
    '2026-06-16',
    29,
    45,
    1253000,
    12500,
    1240500,
    N'VThanh',
    N'Sapo'
);