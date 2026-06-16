namespace CafeChain.Models;

public class RevenueImport
{
    public int RevenueImportId { get; set; }
    public int BranchId { get; set; }
    public DateTime RevenueDate { get; set; }
    public int TotalOrders { get; set; }
    public int TotalItems { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal ActualRevenue { get; set; }
    public string Source { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
