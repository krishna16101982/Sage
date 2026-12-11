namespace SageCommonLib.Models;

/// <summary>A sales user who can be a company's key account manager or account manager.</summary>
public class CompanyPersonOption
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    /// <summary>Active (not inactive or locked): only active people can be newly chosen.</summary>
    public bool IsActive { get; set; }
}
