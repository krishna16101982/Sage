using System.Data;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using SageCommonLib.AppFunctions.Interfaces;
using SageCommonLib.AppValidations;
using SageCommonLib.Models;
using static SageCommonLib.AppFunctions.Sql;

namespace SageCommonLib.AppFunctions;

/// <summary>
/// The company page's extra fields (DDL 045), the same in the Admin and User APIs: checking and cleaning them, the stored
/// procedure parameters (usp_Customer_Create / _Update / _UpdateDetails), reading them back from dbo.vw_CustomerDetails,
/// and the drop-down values. The procedures check that list values and managers can be chosen (usp_Customer_CheckDetails).
/// </summary>
public static partial class CompanyDetails
{
    /// <summary>Which contact may get the monitoring login.</summary>
    public static readonly string[] MonitoringContacts = { "Primary", "IT", "Finance" };

    /// <summary>The company page's lists in dbo.MasterValues.</summary>
    public static readonly string[] ListTypes = { "CompanyFor", "ClientType", "Distributor", "Industry", "BusinessType", "CustomerType" };

    public static class Messages
    {
        public const string InvalidPincode = "Enter a 6-digit pin code.";
        public const string InvalidForeignPincode = "Pin code: up to 10 letters, digits, spaces or dashes.";
        public const string InvalidPan = "Enter a valid 10-character PAN (e.g. AAPFU0939F).";
        public const string InvalidCin = "Enter a valid 21-character CIN (e.g. U72900DL2005PTC123456).";
        public const string InvalidTan = "Enter a valid 10-character TAN (e.g. DELA12345B).";
        public const string ContactNameTooLong = "{0} contact name must be 50 characters or fewer.";
        public const string InvalidContactEmail = "Enter a valid {0} contact email address.";
        public const string InvalidContactPhone = "Enter a 10-digit {0} contact phone number (digits only, +91 optional).";
        public const string InvalidMonitoringContact = "Choose which contact gets the monitoring login: Primary, IT or Finance.";
        public const string InvalidListValue = "Choose the {0} from the list.";
    }

    [GeneratedRegex(@"^[1-9][0-9]{5}$")] private static partial Regex IndianPincodeRegex();
    [GeneratedRegex(@"^[A-Za-z0-9][A-Za-z0-9 -]{1,8}[A-Za-z0-9]$")] private static partial Regex PincodeRegex();
    [GeneratedRegex(@"^[A-Z]{5}[0-9]{4}[A-Z]$")] private static partial Regex PanRegex();
    [GeneratedRegex(@"^[LU][0-9]{5}[A-Z]{2}[0-9]{4}[A-Z]{3}[0-9]{6}$")] private static partial Regex CinRegex();
    [GeneratedRegex(@"^[A-Z]{4}[0-9]{5}[A-Z]$")] private static partial Regex TanRegex();

    private static bool IsIndia(string? _country) => string.IsNullOrWhiteSpace(_country) || _country.Trim().Equals("India", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Checks and cleans the extra fields, adds any errors to <paramref name="_errors"/> and returns the procedure
    /// parameters. Every field is optional: the company form marks the required ones, and the older quick "add company"
    /// on the sales form sends none of them.
    /// </summary>
    public static List<SqlParameter> Prepare(CompanyDetailsInput? _input, string? _country, List<string> _errors)
    {
        CompanyDetailsInput p = _input ?? new CompanyDetailsInput();
        string? _pincode = p.Pincode.NullIfWhiteSpace()?.Trim();
        string? _pan = p.Pan.NullIfWhiteSpace()?.Trim().ToUpperInvariant();
        string? _cin = p.Cin.NullIfWhiteSpace()?.Trim().ToUpperInvariant();
        string? _tan = p.Tan.NullIfWhiteSpace()?.Trim().ToUpperInvariant();
        string? _monitoring = p.MonitoringContact.NullIfWhiteSpace()?.Trim();

        if (_pincode != null)
        {
            if (IsIndia(_country) && !IndianPincodeRegex().IsMatch(_pincode)) _errors.Add(Messages.InvalidPincode);
            else if (!IsIndia(_country) && !PincodeRegex().IsMatch(_pincode)) _errors.Add(Messages.InvalidForeignPincode);
        }
        if (_pan != null && !PanRegex().IsMatch(_pan)) _errors.Add(Messages.InvalidPan);
        if (_cin != null && !CinRegex().IsMatch(_cin)) _errors.Add(Messages.InvalidCin);
        if (_tan != null && !TanRegex().IsMatch(_tan)) _errors.Add(Messages.InvalidTan);

        (string? Name, string? Email, string? Phone) _it = Contact(p.ItContactName, p.ItContactEmail, p.ItContactPhone, "IT", _errors);
        (string? Name, string? Email, string? Phone) _finance = Contact(p.FinanceContactName, p.FinanceContactEmail, p.FinanceContactPhone, "Finance", _errors);

        if (_monitoring != null)
        {
            string? _known = MonitoringContacts.FirstOrDefault(m => m.Equals(_monitoring, StringComparison.OrdinalIgnoreCase));
            if (_known == null) _errors.Add(Messages.InvalidMonitoringContact);
            _monitoring = _known;
        }

        foreach ((int? _value, string _label) in new[]
        {
            (p.IndustryId, "industry"), (p.BusinessTypeId, "business type"), (p.CustomerTypeId, "type of customer"),
            (p.CompanyForId, "company for"), (p.ClientTypeId, "client type"), (p.DistributorId, "distributor")
        })
        {
            if (_value.HasValue && _value.Value <= 0) _errors.Add(string.Format(Messages.InvalidListValue, _label));
        }

        return new List<SqlParameter>
        {
            P("@Pincode", _pincode), P("@PAN", _pan), P("@CIN", _cin), P("@TAN", _tan),
            P("@IndustryId", p.IndustryId), P("@BusinessTypeId", p.BusinessTypeId), P("@CustomerTypeId", p.CustomerTypeId),
            P("@ItContactName", _it.Name), P("@ItContactEmail", _it.Email), P("@ItContactPhone", _it.Phone),
            P("@FinanceContactName", _finance.Name), P("@FinanceContactEmail", _finance.Email), P("@FinanceContactPhone", _finance.Phone),
            P("@MonitoringContact", _monitoring),
            P("@CompanyForId", p.CompanyForId), P("@ClientTypeId", p.ClientTypeId), P("@DistributorId", p.DistributorId),
            P("@KeyAccountManagerId", p.KeyAccountManagerId), P("@AccountManagerId", p.AccountManagerId)
        };
    }

    private static (string? Name, string? Email, string? Phone) Contact(string? _name, string? _email, string? _phone, string _label, List<string> _errors)
    {
        string? _cleanName = Clean(_name);
        string? _cleanEmail = _email.NullIfWhiteSpace()?.Trim();
        string? _cleanPhone = _phone.NullIfWhiteSpace()?.Trim();
        if ((_cleanName?.Length ?? 0) > 50) _errors.Add(string.Format(Messages.ContactNameTooLong, _label));
        if (_cleanEmail != null && !ValidationFunctions.IsValidEmail(_cleanEmail)) _errors.Add(string.Format(Messages.InvalidContactEmail, _label));
        if (_cleanPhone != null && !ValidationFunctions.IsValidPhone(_cleanPhone)) _errors.Add(string.Format(Messages.InvalidContactPhone, _label));
        return (_cleanName, _cleanEmail, _cleanPhone);
    }

    /// <summary>Copies the extra fields from a dbo.vw_CustomerDetails row.</summary>
    public static void Map(DataRow _row, CompanyDetailsView _target)
    {
        _target.Pincode = _row.GetText("Pincode");
        _target.Pan = _row.GetText("PAN");
        _target.Cin = _row.GetText("CIN");
        _target.Tan = _row.GetText("TAN");
        _target.IndustryId = _row.GetNullableInt("IndustryId");
        _target.IndustryName = _row.GetText("IndustryName");
        _target.BusinessTypeId = _row.GetNullableInt("BusinessTypeId");
        _target.BusinessTypeName = _row.GetText("BusinessTypeName");
        _target.CustomerTypeId = _row.GetNullableInt("CustomerTypeId");
        _target.CustomerTypeName = _row.GetText("CustomerTypeName");
        _target.ItContactName = _row.GetText("ItContactName");
        _target.ItContactEmail = _row.GetText("ItContactEmail");
        _target.ItContactPhone = _row.GetText("ItContactPhone");
        _target.FinanceContactName = _row.GetText("FinanceContactName");
        _target.FinanceContactEmail = _row.GetText("FinanceContactEmail");
        _target.FinanceContactPhone = _row.GetText("FinanceContactPhone");
        _target.MonitoringContact = _row.GetText("MonitoringContact");
        _target.CompanyForId = _row.GetNullableInt("CompanyForId");
        _target.CompanyForName = _row.GetText("CompanyForName");
        _target.ClientTypeId = _row.GetNullableInt("ClientTypeId");
        _target.ClientTypeName = _row.GetText("ClientTypeName");
        _target.DistributorId = _row.GetNullableInt("DistributorId");
        _target.DistributorName = _row.GetText("DistributorName");
        _target.KeyAccountManagerId = _row.GetNullableGuid("KeyAccountManagerId");
        _target.KeyAccountManagerName = _row.GetText("KeyAccountManagerName");
        _target.AccountManagerId = _row.GetNullableGuid("AccountManagerId");
        _target.AccountManagerName = _row.GetText("AccountManagerName");
        _target.I2k2CompanyId = _row.Table.Columns.Contains("I2k2CompanyId") ? _row.GetNullableLong("I2k2CompanyId") : null;
    }

    /// <summary>The extra fields for an audit record (before / after).</summary>
    public static object Snapshot(CompanyDetailsView? c) => c == null ? null! : new
    {
        c.Pincode, c.Pan, c.Cin, c.Tan, Industry = c.IndustryName, BusinessType = c.BusinessTypeName, CustomerType = c.CustomerTypeName,
        c.ItContactName, c.ItContactEmail, c.ItContactPhone, c.FinanceContactName, c.FinanceContactEmail, c.FinanceContactPhone, c.MonitoringContact,
        CompanyFor = c.CompanyForName, ClientType = c.ClientTypeName, Distributor = c.DistributorName,
        KeyAccountManager = c.KeyAccountManagerName, AccountManager = c.AccountManagerName
    };

    /// <summary>The company page's drop-downs: every list value and every sales user (not deleted), with IsActive.</summary>
    public static async Task<(CompanyOptions? options, Models.Interfaces.IFunctionReturn functionReturn)> GetOptionsAsync(
        IDatabaseFunctions _databaseFunctions, string _methodName, CancellationToken _ct)
    {
        var _options = new CompanyOptions();
        StringBuilder _sqlQuery = new StringBuilder();
        _sqlQuery.Append(" SELECT MasterType, Id, Name, IsActive FROM dbo.MasterValues ");
        _sqlQuery.Append(" WHERE MasterType IN ('CompanyFor', 'ClientType', 'Distributor', 'Industry', 'BusinessType', 'CustomerType') ");
        _sqlQuery.Append(" ORDER BY MasterType, SortOrder, Name ");
        (Models.Interfaces.IFunctionReturn _functionReturn, DataTable _values) = await _databaseFunctions.ExecuteSelectDataTableAsync(_sqlQuery.ToString(), null, _methodName, _ct);
        if (!_functionReturn.Status) return (null, _functionReturn);
        foreach (DataRow _row in _values.Rows)
        {
            var _value = new CompanyListOption { Id = _row.GetInt("Id"), Name = _row.GetText("Name") ?? string.Empty, IsActive = _row.GetBool("IsActive") };
            switch (_row.GetText("MasterType"))
            {
                case "CompanyFor": _options.CompanyFor.Add(_value); break;
                case "ClientType": _options.ClientTypes.Add(_value); break;
                case "Distributor": _options.Distributors.Add(_value); break;
                case "Industry": _options.Industries.Add(_value); break;
                case "BusinessType": _options.BusinessTypes.Add(_value); break;
                case "CustomerType": _options.CustomerTypes.Add(_value); break;
            }
        }

        _sqlQuery = new StringBuilder();
        _sqlQuery.Append(" SELECT PublicId, CONCAT(FirstName, N' ', LastName) AS Name, CAST(CASE WHEN Status = 'Active' THEN 1 ELSE 0 END AS BIT) AS IsActive ");
        _sqlQuery.Append(" FROM dbo.SalesUsers WHERE IsDeleted = 0 ORDER BY FirstName, LastName ");
        (_functionReturn, DataTable _people) = await _databaseFunctions.ExecuteSelectDataTableAsync(_sqlQuery.ToString(), null, _methodName, _ct);
        if (!_functionReturn.Status) return (null, _functionReturn);
        _options.SalesUsers = _people.MapRows(_row => new CompanyPersonOption
        {
            Id = _row.GetGuid("PublicId"), Name = _row.GetText("Name") ?? string.Empty, IsActive = _row.GetBool("IsActive")
        });
        return (_options, _functionReturn);
    }
}
