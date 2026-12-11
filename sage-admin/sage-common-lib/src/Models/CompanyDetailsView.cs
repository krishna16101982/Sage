namespace SageCommonLib.Models;

/// <summary>The company page's extra fields as read back (dbo.vw_CustomerDetails): the ids plus their names.</summary>
public class CompanyDetailsView : CompanyDetailsInput
{
    public string? IndustryName { get; set; }
    public string? BusinessTypeName { get; set; }
    public string? CustomerTypeName { get; set; }
    public string? CompanyForName { get; set; }
    public string? ClientTypeName { get; set; }
    public string? DistributorName { get; set; }
    public string? KeyAccountManagerName { get; set; }
    public string? AccountManagerName { get; set; }
    /// <summary>The company's id in i2k2 (added through the i2k2 API), or null.</summary>
    public long? I2k2CompanyId { get; set; }
}
