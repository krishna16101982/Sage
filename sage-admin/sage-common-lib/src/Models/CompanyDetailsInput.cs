namespace SageCommonLib.Models;

/// <summary>
/// The company page's fields beyond the name, primary contact, GSTIN and address (DDL 045). The Admin and User APIs'
/// company bodies and company DTOs inherit them, so both panels send and read the same names.
/// List values are dbo.MasterValues ids; the two managers are sales users' public ids.
/// </summary>
public class CompanyDetailsInput
{
    public string? Pincode { get; set; }
    public string? Pan { get; set; }
    public string? Cin { get; set; }
    public string? Tan { get; set; }
    public int? IndustryId { get; set; }
    public int? BusinessTypeId { get; set; }
    public int? CustomerTypeId { get; set; }

    public string? ItContactName { get; set; }
    public string? ItContactEmail { get; set; }
    public string? ItContactPhone { get; set; }
    public string? FinanceContactName { get; set; }
    public string? FinanceContactEmail { get; set; }
    public string? FinanceContactPhone { get; set; }
    /// <summary>Which contact gets the monitoring (Cacti / Zabbix) login: Primary, IT, Finance, or none.</summary>
    public string? MonitoringContact { get; set; }

    // Shown on the edit page only.
    /// <summary>Our selling company (list CompanyFor).</summary>
    public int? CompanyForId { get; set; }
    public int? ClientTypeId { get; set; }
    public int? DistributorId { get; set; }
    public Guid? KeyAccountManagerId { get; set; }
    public Guid? AccountManagerId { get; set; }
}
