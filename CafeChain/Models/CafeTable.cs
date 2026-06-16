namespace CafeChain.Models;

public class CafeTable
{
    public int TableId { get; set; }
    public int BranchId { get; set; }
    public string TableName { get; set; } = string.Empty;
    public int? Capacity { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? BranchName { get; set; }
}
