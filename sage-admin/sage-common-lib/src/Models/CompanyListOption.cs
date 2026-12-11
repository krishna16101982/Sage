namespace SageCommonLib.Models;

/// <summary>One value of a company page list (dbo.MasterValues).</summary>
public class CompanyListOption
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}
