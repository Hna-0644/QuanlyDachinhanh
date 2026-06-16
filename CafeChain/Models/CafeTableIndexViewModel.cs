namespace CafeChain.Models;

public class CafeTableIndexViewModel
{
    public int SelectedBranchId { get; set; }
    public string SelectedZone { get; set; } = "A";
    public List<Branch> Branches { get; set; } = new();
    public List<CafeTable> Tables { get; set; } = new();
    public Dictionary<string, List<CafeTable>> Zones { get; set; } = new();
}
