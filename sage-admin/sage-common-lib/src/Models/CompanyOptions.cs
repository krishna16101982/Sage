namespace SageCommonLib.Models;

/// <summary>
/// The company page's drop-downs (GET .../customers/options in both APIs). Every value is listed with IsActive: the form
/// offers active values only, but still shows a turned-off value that a company already has.
/// </summary>
public class CompanyOptions
{
    public List<CompanyListOption> CompanyFor { get; set; } = new();
    public List<CompanyListOption> ClientTypes { get; set; } = new();
    public List<CompanyListOption> Distributors { get; set; } = new();
    public List<CompanyListOption> Industries { get; set; } = new();
    public List<CompanyListOption> BusinessTypes { get; set; } = new();
    public List<CompanyListOption> CustomerTypes { get; set; } = new();
    /// <summary>Sales users (persons and managers) for key account manager and account manager.</summary>
    public List<CompanyPersonOption> SalesUsers { get; set; } = new();
}
