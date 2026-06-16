namespace CafeChain.Models;

public class Platform
{
    public int PlatformId { get; set; }
    public int BranchId { get; set; }
    public string PlatformName { get; set; } = string.Empty;
    public string? AccessToken { get; set; }
    public string? RefreshToken { get; set; }
    public bool IsActive { get; set; }
    public string? BranchName { get; set; }
}
