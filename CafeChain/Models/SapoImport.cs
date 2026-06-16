namespace CafeChain.Models;

public class SapoImport
{
    public int BranchId { get; set; }
    public int PlatformId { get; set; }
    public List<SapoOrder> Orders { get; set; } = new();
    public string? ImportMessage { get; set; }
}

public class SapoOrder
{
    public string? OrderId { get; set; }
    public DateTime OrderDate { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal FinalAmount { get; set; }
    public string? OrderStatus { get; set; }
    public string? PaymentMethod { get; set; }
}
