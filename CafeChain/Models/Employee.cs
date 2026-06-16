namespace CafeChain.Models;

public class Employee
{
    public int EmployeeId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Position { get; set; }
    public decimal SalaryPerHour { get; set; }
    public string? Username { get; set; }
    public string? PasswordHash { get; set; }
    public string? Role { get; set; }
    public int BranchId { get; set; }
    public bool Status { get; set; }
    public string? BranchName { get; set; }
}
