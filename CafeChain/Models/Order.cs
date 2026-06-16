namespace CafeChain.Models;

public class Order
{
    public long OrderId { get; set; }
    public int BranchId { get; set; }
    public int PlatformId { get; set; }
    public string? ExternalOrderId { get; set; }
    public DateTime OrderDate { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal FinalAmount { get; set; }
    public string OrderStatus { get; set; } = string.Empty;
    public string? PaymentMethod { get; set; }
    public string? BranchName { get; set; }
    public string? PlatformName { get; set; }
}
