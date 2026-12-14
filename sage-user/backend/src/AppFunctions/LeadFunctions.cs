using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using SageCommonLib.AppFunctions;
using SageCommonLib.AppFunctions.Interfaces;
using SageCommonLib.AppValidations;
using SageCommonLib.Globals;
using SageCommonLib.Models;
using SageCommonLib.Models.Interfaces;
using SageCommonLib.Models.Paging;
using SageUserApi.AppFunctions.Interfaces;
using SageUserApi.AppValidations;
using SageUserApi.Models;
using SageUserApi.Models.Filter;
using SageUserApi.Models.HttpPost;
using SP = SageUserApi.Globals.ApplicationDatabaseConstants.StoredProcedures;
using static SageCommonLib.AppFunctions.Sql;

namespace SageUserApi.AppFunctions
{
    /// <summary>
    /// Lead Records (DDL 035). A sales user sees the leads they created, generated or are assigned to, a manager also their team's; the creator and the creator's manager change it; managers
    /// delete it (hidden, never removed). Lists and paging come from dbo.usp_Lead_GetPaged, never from the browser.
    /// </summary>
    public class LeadFunctions : ILeadFunctions
    {
        private static readonly string[] SortKeys = { "leadNumber", "leadDate", "company", "revenue", "aging" };
        private static readonly string[] AgingBuckets = { "lt7", "7to30", "31to60", "gt60" };
        private const int MaxTextLength = 2000;
        /// <summary>Fixed rows of dbo.LeadStatuses / dbo.LeadTypes (DDL 035).</summary>
        private const int LeadStatusOpen = 1;
        /// <summary>dbo.LeadStatuses PROPOSAL (DDL 056, fixed id).</summary>
        private const int LeadStatusProposal = 9;
        private const int LeadTypeSelfWorking = 1;

        private readonly ILoggerFunctions _loggerFunctions;
        private readonly IDatabaseFunctions _databaseFunctions;

        public LeadFunctions(ILoggerFunctions __loggerFunctions, IDatabaseFunctions __databaseFunctions)
        {
            _loggerFunctions = __loggerFunctions;
            _databaseFunctions = __databaseFunctions;
        }

        #region Helpers

        private static LeadDto Map(DataRow _row) => new LeadDto
        {
            Id = _row.GetGuid("PublicId"),
            LeadNumber = _row.GetText("LeadNumber"),
            CompanyId = _row.GetGuid("CustomerPublicId"),
            CompanyName = _row.GetText("CompanyName"),
            ClientName = _row.GetText("ClientName"),
            ClientDesignation = _row.GetText("ClientDesignation"),
            ClientEmail = _row.GetText("ClientEmail"),
            ClientPhone = _row.GetText("ClientPhone"),
            SecondaryClientName = _row.GetText("SecondaryClientName"),
            SecondaryClientDesignation = _row.GetText("SecondaryClientDesignation"),
            SecondaryClientEmail = _row.GetText("SecondaryClientEmail"),
            SecondaryClientPhone = _row.GetText("SecondaryClientPhone"),
            ProductId = _row.GetNullableInt("ProductId"),
            ProductName = _row.GetText("ProductName"),
            ProductIds = (_row.GetText("ProductIds") ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToList(),
            ProductNames = _row.GetText("ProductNames"),
            SourceId = _row.GetNullableInt("SourceId"),
            SourceName = _row.GetText("SourceName"),
            Requirement = _row.GetText("Requirement"),
            StatusId = _row.GetInt("StatusId"),
            StatusCode = _row.GetText("StatusCode"),
            StatusName = _row.GetText("StatusName"),
            TypeId = _row.GetInt("TypeId"),
            TypeName = _row.GetText("TypeName"),
            GeneratedById = _row.GetGuid("GeneratedByPublicId"),
            GeneratedByName = _row.GetText("GeneratedByName"),
            AssignedId = _row.GetGuid("AssignedPublicId"),
            AssignedName = _row.GetText("AssignedName"),
            MonthlyExpectedRevenue = _row.GetNullableDecimal("MonthlyExpectedRevenue"),
            BillingCycleId = _row.GetNullableInt("BillingCycleId"),
            BillingCycleName = _row.GetText("BillingCycleName"),
            NextFollowUpDate = _row.GetNullableDate("NextFollowUpDate"),
            LeadDate = _row.GetDate("LeadDate"),
            ClosingDate = _row.GetNullableDate("ClosingDate"),
            Remarks = _row.GetText("Remarks"),
            ClientAddress = _row.GetText("ClientAddress"),
            ClientCity = _row.GetText("ClientCity"),
            ClientState = _row.GetText("ClientState"),
            ClientCountry = _row.GetText("ClientCountry"),
            Website = _row.GetText("Website"),
            FollowUpTime = _row["FollowUpTime"] is TimeSpan _time ? _time.ToString(@"hh\:mm") : null,
            StatusReason = _row.GetText("StatusReason"),
            AgingDays = _row.GetInt("AgingDays"),
            SaleId = _row.GetNullableGuid("SalePublicId"),
            SaleNumber = _row.GetText("SaleNumber"),
            CreatedByName = _row.GetText("CreatedByName"),
            CreatedAtUtc = _row.GetUtc("CreatedAtUtc"),
            UpdatedAtUtc = _row.GetNullableUtc("UpdatedAtUtc"),
            CanEdit = _row.GetBool("CanEdit"),
            CanDelete = _row.GetBool("CanDelete"),
            CanOrder = _row.GetBool("CanOrder"),
            QuoteId = _row.GetNullableGuid("QuotePublicId"),
            QuoteNumber = _row.GetText("QuoteNumber"),
            QuoteStatus = _row.GetText("QuoteStatus")
        };

        /// <summary>One lead (not deleted) with what _user may do with it, or null.</summary>
        private async Task<LeadDto> ReadOneAsync(Guid _id, SalesUserContext _user, CancellationToken _ct)
        {
            (IFunctionReturn _functionReturn, DataTable _dataTable) = await _databaseFunctions.ExecuteProcedureDataTableAsync(SP.LeadGetPaged, new[]
            {
                P("@ActorSalesUserId", _user.Id), P("@LeadPublicId", _id), P("@Offset", 0), P("@PageSize", 1), IntOut("@TotalCount")
            }, "F:Lead:ReadOne", _ct);
            EnsureRead(_functionReturn);
            DataRow _row = _dataTable.FirstRow();
            return _row == null ? null : Map(_row);
        }

        private static IFunctionReturn Invalid(List<string> _errors, string _methodName)
            => new FunctionReturn { Status = false, MessageType = Constants.ReturnMessageTypes.ValidationError, Message = _errors, HttpStatusCode = Constants.HttpStatusCodes.BadRequest, MethodName = _methodName };

        private static IFunctionReturn Forbidden(string _message, string _methodName)
            => FunctionReturn.Fail(Constants.ReturnMessageTypes.PermissionDenied, _message, Constants.HttpStatusCodes.Forbidden, _methodName);

        private static IFunctionReturn NotFound(string _methodName) => ApplicationCommonFunctions.NotFound("Lead not found.", _methodName);

        /// <summary>Trims and checks a contact; problems go to _errors.</summary>
        private static (string name, string designation, string email, string phone) Contact(string _name, string _designation, string _email, string _phone, string _who, List<string> _errors)
        {
            string _n = Clean(_name), _d = Clean(_designation), _e = _email.NullIfWhiteSpace(), _p = _phone.NullIfWhiteSpace();
            if (_n != null && _n.Length > 150) _errors.Add($"The {_who} name must be 150 characters or fewer.");
            if (_d != null && _d.Length > 100) _errors.Add($"The {_who} designation must be 100 characters or fewer.");
            if (_e != null && (!ValidationFunctions.IsValidEmail(_e) || _e.Length > 256)) _errors.Add($"Enter a valid {_who} email.");
            if (_p != null && !ValidationFunctions.IsValidPhone(_p)) _errors.Add($"Enter a 10-digit {_who} contact number.");
            return (_n, _d, _e, _p);
        }

        /// <summary>Fields the lead form does not show, left out of the body: a changed lead keeps its values, a new lead gets
        /// Self Working, the signed-in user (generated by and assigned) and today.</summary>
        private static void FillHidden(HttpLeadPostParams _params, LeadDto _before, SalesUserContext _user)
        {
            if (_before == null)
            {
                _params.TypeId ??= LeadTypeSelfWorking;
                _params.GeneratedById ??= _user.PublicId;
                _params.AssignedId ??= _user.PublicId;
                _params.LeadDate ??= DateOnly.FromDateTime(DateTime.UtcNow.AddMinutes(330));
                return;
            }
            _params.ClientDesignation ??= _before.ClientDesignation;
            if (_params.SecondaryClientName == null && _params.SecondaryClientDesignation == null && _params.SecondaryClientEmail == null && _params.SecondaryClientPhone == null)
            {
                _params.SecondaryClientName = _before.SecondaryClientName;
                _params.SecondaryClientDesignation = _before.SecondaryClientDesignation;
                _params.SecondaryClientEmail = _before.SecondaryClientEmail;
                _params.SecondaryClientPhone = _before.SecondaryClientPhone;
            }
            _params.TypeId ??= _before.TypeId;
            _params.GeneratedById ??= _before.GeneratedById;
            _params.AssignedId ??= _before.AssignedId;
            _params.BillingCycleId ??= _before.BillingCycleId;
            _params.LeadDate ??= _before.LeadDate;
            _params.Remarks ??= _before.Remarks;
        }

        /// <summary>Checks the body and builds the parameters of dbo.usp_Lead_Save (everything but the lead id and actor).</summary>
        private static (List<SqlParameter> parameters, List<string> errors) Prepare(HttpLeadPostParams _params, Guid _companyId)
        {
            var _errors = new List<string>();
            string Text(string _value, int _max, string _label)
            {
                string _clean = Clean(_value);
                if (_clean != null && _clean.Length > _max) _errors.Add($"{_label} must be {_max} characters or fewer.");
                return _clean;
            }
            string _address = Text(_params.ClientAddress?.Replace("\r\n", "\n"), 500, "Street address");
            string _city = Text(_params.ClientCity, 100, "City");
            string _state = Text(_params.ClientState, 100, "State");
            string _country = Text(_params.ClientCountry, 100, "Country");
            string _website = Text(_params.Website, 256, "Web site");
            if (_website != null && _website.Any(char.IsWhiteSpace)) _errors.Add("Enter a valid web site.");
            string _statusReason = Text(_params.StatusReason?.Replace("\r\n", "\n"), 500, "Junk status reason");
            TimeSpan? _followUpTime = null;
            if (!string.IsNullOrWhiteSpace(_params.FollowUpTime))
            {
                if (TimeOnly.TryParseExact(_params.FollowUpTime.Trim(), "HH:mm", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out TimeOnly _t))
                    _followUpTime = _t.ToTimeSpan();
                else
                    _errors.Add("Enter the follow up time as HH:mm.");
            }
            List<int> _productIds = (_params.ProductIds ?? (_params.ProductId > 0 ? new List<int> { _params.ProductId.Value } : new List<int>()))
                .Where(x => x > 0).Distinct().ToList();
            if (_productIds.Count > 50) _errors.Add("Choose at most 50 products.");
            var _primary = Contact(_params.ClientName, _params.ClientDesignation, _params.ClientEmail, _params.ClientPhone, "client", _errors);
            var _secondary = Contact(_params.SecondaryClientName, _params.SecondaryClientDesignation, _params.SecondaryClientEmail, _params.SecondaryClientPhone, "secondary client", _errors);
            string _requirement = Clean(_params.Requirement?.Replace("\r\n", "\n"));
            string _remarks = Clean(_params.Remarks?.Replace("\r\n", "\n"));
            if (_requirement != null && _requirement.Length > MaxTextLength) _errors.Add($"Requirement must be {MaxTextLength} characters or fewer.");
            if (_remarks != null && _remarks.Length > MaxTextLength) _errors.Add($"Remarks must be {MaxTextLength} characters or fewer.");
            if (_params.StatusId <= 0) _errors.Add("Choose the lead status.");
            if (!(_params.TypeId > 0)) _errors.Add("Choose the lead type.");
            if (!_params.GeneratedById.HasValue || _params.GeneratedById == Guid.Empty) _errors.Add("Choose who generated the lead.");
            if (!_params.AssignedId.HasValue || _params.AssignedId == Guid.Empty) _errors.Add("Choose the assigned person.");
            if (_params.MonthlyExpectedRevenue.HasValue && (_params.MonthlyExpectedRevenue < 0 || _params.MonthlyExpectedRevenue > 999_999_999_999m
                || decimal.Round(_params.MonthlyExpectedRevenue.Value, 2) != _params.MonthlyExpectedRevenue.Value))
                _errors.Add("Monthly expected revenue must be 0 or more, with at most 2 decimals.");
            if (!_params.LeadDate.HasValue) _errors.Add("Enter the created date.");
            if (_errors.Count > 0) return (null, _errors);

            return (new List<SqlParameter>
            {
                P("@CustomerPublicId", _companyId),
                P("@ClientName", _primary.name), P("@ClientDesignation", _primary.designation), P("@ClientEmail", _primary.email), P("@ClientPhone", _primary.phone),
                P("@SecondaryClientName", _secondary.name), P("@SecondaryClientDesignation", _secondary.designation),
                P("@SecondaryClientEmail", _secondary.email), P("@SecondaryClientPhone", _secondary.phone),
                P("@ProductIds", _productIds.Count > 0 ? string.Join(",", _productIds) : null), P("@SourceId", _params.SourceId > 0 ? _params.SourceId : null),
                P("@Requirement", _requirement), P("@StatusId", _params.StatusId), P("@TypeId", _params.TypeId),
                P("@GeneratedByPublicId", _params.GeneratedById), P("@AssignedPublicId", _params.AssignedId),
                Money("@MonthlyExpectedRevenue", _params.MonthlyExpectedRevenue), P("@BillingCycleId", _params.BillingCycleId > 0 ? _params.BillingCycleId : null),
                Date("@NextFollowUpDate", _params.NextFollowUpDate), Date("@LeadDate", _params.LeadDate), Date("@ClosingDate", _params.ClosingDate),
                P("@Remarks", _remarks),
                P("@ClientAddress", _address), P("@ClientCity", _city), P("@ClientState", _state), P("@ClientCountry", _country),
                P("@Website", _website), new SqlParameter("@FollowUpTime", System.Data.SqlDbType.Time) { Scale = 0, Value = (object)_followUpTime ?? DBNull.Value },
                P("@StatusReason", _statusReason)
            }, _errors);
        }

        private static object AuditOf(LeadDto l) => l == null ? null : new
        {
            l.LeadNumber, l.CompanyName, l.ClientName, l.ClientEmail, l.ClientPhone, l.ProductNames, l.SourceName, l.StatusName, l.TypeName,
            l.GeneratedByName, l.AssignedName, l.MonthlyExpectedRevenue, l.BillingCycleName, l.NextFollowUpDate, l.FollowUpTime, l.LeadDate,
            l.ClosingDate, l.Website, l.StatusReason
        };

        #endregion

        public async Task<(PagedResult<LeadDto> result, IFunctionReturn functionReturn)> GetLeadsAsync(LeadFilter _filter, SalesUserContext _user, CancellationToken _ct = default)
        {
            #region Local Variables
            string _methodName = "F:Lead:GetLeads";
            PagedResult<LeadDto> _result = null;
            IFunctionReturn _functionReturn = new FunctionReturn();
            PaginationParams _paging = null;
            string _search = null;
            string _aging = null;
            SqlParameter _totalCount = null;
            DataTable _dataTable = null;
            #endregion

            try
            {
                _filter ??= new LeadFilter();
                _paging = new Pagination().GetPagingParams(_filter, SortKeys, "leadNumber");
                _search = string.IsNullOrWhiteSpace(_filter.Search) ? null : "%" + _filter.Search.Trim().EscapeLike() + "%";
                _aging = Array.IndexOf(AgingBuckets, _filter.Aging) >= 0 ? _filter.Aging : null;
                _totalCount = IntOut("@TotalCount");

                (_functionReturn, _dataTable) = await _databaseFunctions.ExecuteProcedureDataTableAsync(SP.LeadGetPaged, new[]
                {
                    P("@ActorSalesUserId", _user.Id), P("@Search", _search), P("@StatusId", _filter.StatusId), P("@ProductId", _filter.ProductId),
                    P("@AssignedPublicId", _filter.AssignedId), P("@GeneratedByPublicId", _filter.GeneratedById), P("@Aging", _aging),
                    Date("@From", _filter.From), Date("@To", _filter.To), P("@WithoutOrder", _filter.WithoutOrder),
                    P("@SortBy", _paging.SortBy), P("@SortDirection", _paging.SortDirection), P("@Offset", _paging.Offset), P("@PageSize", _paging.PageSize),
                    _totalCount
                }, _methodName, _ct);
                if (_functionReturn.Status == false)
                {
                    _result = null;
                }
                else
                {
                    _result = new PagedResult<LeadDto>
                    {
                        Items = _dataTable.MapRows(Map),
                        Page = _paging.Page,
                        PageSize = _paging.PageSize,
                        TotalCount = OutInt(_totalCount)
                    };
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                _result = null;
                _functionReturn = ApplicationCommonFunctions.SystemError(_methodName);
            }

            return (_result, _functionReturn);
        }

        public async Task<(LeadSummary summary, IFunctionReturn functionReturn)> GetSummaryAsync(bool _mine, SalesUserContext _user, CancellationToken _ct = default)
        {
            #region Local Variables
            string _methodName = "F:Lead:GetSummary";
            LeadSummary _summary = null;
            IFunctionReturn _functionReturn = new FunctionReturn();
            DataTable _dataTable = null;
            #endregion

            try
            {
                (_functionReturn, _dataTable) = await _databaseFunctions.ExecuteProcedureDataTableAsync(SP.LeadSummary, new[]
                {
                    P("@ActorSalesUserId", _user.Id), P("@Mine", _mine)
                }, _methodName, _ct);
                if (_functionReturn.Status == false)
                {
                    _summary = null;
                }
                else
                {
                    _summary = new LeadSummary();
                    foreach (DataRow _row in _dataTable.Rows)
                    {
                        var _item = new LeadSummaryItem
                        {
                            Id = _row.GetInt("Id"), Code = _row.GetText("Code"), Name = _row.GetText("Name"),
                            Total = _row.GetInt("Total"), Won = _row.GetInt("Won"), Revenue = _row.GetDecimal("Revenue")
                        };
                        switch (_row.GetText("Section"))
                        {
                            case "Total":
                                _summary.TotalLeads = _item.Total;
                                _summary.WonLeads = _item.Won;
                                _summary.WonRevenueMonthly = _item.Revenue;
                                break;
                            case "Status": _summary.Statuses.Add(_item); break;
                            case "Source": _summary.Sources.Add(_item); break;
                            case "Aging": _summary.Aging.Add(_item); break;
                            case "Type": _summary.Types.Add(_item); break;
                            case "Product": _summary.Products.Add(_item); break;
                        }
                    }
                    _summary.Statuses = _summary.Statuses.OrderBy(x => x.Id).ToList();
                    _summary.Aging = _summary.Aging.OrderBy(x => x.Id).ToList();
                    _summary.Sources = _summary.Sources.OrderByDescending(x => x.Total).ThenBy(x => x.Name).ToList();
                    _summary.Products = _summary.Products.OrderByDescending(x => x.Revenue).ThenBy(x => x.Name).ToList();
                    _summary.ConversionRate = _summary.TotalLeads > 0 ? decimal.Round(_summary.WonLeads * 100m / _summary.TotalLeads, 2) : 0m;
                    _summary.WonRevenueAnnualized = _summary.WonRevenueMonthly * 12;
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                _summary = null;
                _functionReturn = ApplicationCommonFunctions.SystemError(_methodName);
            }

            return (_summary, _functionReturn);
        }

        public async Task<(LeadDto lead, IFunctionReturn functionReturn)> GetLeadAsync(Guid _id, SalesUserContext _user, CancellationToken _ct = default)
        {
            #region Local Variables
            string _methodName = "F:Lead:GetLead";
            LeadDto _lead = null;
            IFunctionReturn _functionReturn = new FunctionReturn();
            #endregion

            try
            {
                _lead = await ReadOneAsync(_id, _user, _ct);
                if (_lead == null)
                {
                    _lead = null;
                    _functionReturn = NotFound(_methodName);
                }
                else
                {
                    _functionReturn = new FunctionReturn { MethodName = _methodName };
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                _lead = null;
                _functionReturn = ApplicationCommonFunctions.SystemError(_methodName);
            }

            return (_lead, _functionReturn);
        }

        public async Task<(LeadOptions options, IFunctionReturn functionReturn)> GetOptionsAsync(CancellationToken _ct = default)
        {
            #region Local Variables
            string _methodName = "F:Lead:GetOptions";
            LeadOptions _options = null;
            IFunctionReturn _functionReturn = new FunctionReturn();
            StringBuilder _sqlQuery = null;
            #endregion

            try
            {
                _options = new LeadOptions();
                async Task<DataTable> Read(string _sql)
                {
                    (IFunctionReturn _read, DataTable _table) = await _databaseFunctions.ExecuteSelectDataTableAsync(_sql, null, _methodName, _ct);
                    EnsureRead(_read);
                    return _table;
                }

                _sqlQuery = new StringBuilder();
                _sqlQuery.Append(" SELECT 'Product' AS List, Id, Name, SortOrder, CategoryId FROM dbo.LeadProducts WHERE IsActive = 1 ");
                _sqlQuery.Append(" UNION ALL SELECT 'Source', Id, Name, SortOrder, CAST(NULL AS BIGINT) FROM dbo.LeadSources WHERE IsActive = 1 ");
                _sqlQuery.Append(" UNION ALL SELECT 'BillingCycle', Id, Name, SortOrder, CAST(NULL AS BIGINT) FROM dbo.LeadBillingCycles WHERE IsActive = 1 ");
                _sqlQuery.Append(" ORDER BY List, SortOrder, Name ");
                foreach (DataRow _row in (await Read(_sqlQuery.ToString())).Rows)
                {
                    var _value = new LeadListOption { Id = _row.GetInt("Id"), Name = _row.GetText("Name"), CategoryId = _row.IsNull("CategoryId") ? null : _row.GetLong("CategoryId") };
                    switch (_row.GetText("List"))
                    {
                        case "Product": _options.Products.Add(_value); break;
                        case "Source": _options.Sources.Add(_value); break;
                        case "BillingCycle": _options.BillingCycles.Add(_value); break;
                    }
                }

                // Product categories with active lead products: the Category drop-down that filters the products.
                _options.Categories = (await Read(
                    " SELECT c.Id, c.Name FROM dbo.ProductCategories c " +
                    " WHERE c.IsActive = 1 AND EXISTS (SELECT 1 FROM dbo.LeadProducts p WHERE p.CategoryId = c.Id AND p.IsActive = 1) " +
                    " ORDER BY c.SortOrder, c.Name ")).MapRows(_row => new LeadCategoryOption { Id = _row.GetLong("Id"), Name = _row.GetText("Name") });

                _sqlQuery = new StringBuilder();
                _sqlQuery.Append(" SELECT 'Status' AS List, Id, Code, Name, SortOrder FROM dbo.LeadStatuses ");
                _sqlQuery.Append(" UNION ALL SELECT 'Type', Id, Code, Name, SortOrder FROM dbo.LeadTypes ");
                _sqlQuery.Append(" ORDER BY List, SortOrder ");
                foreach (DataRow _row in (await Read(_sqlQuery.ToString())).Rows)
                {
                    var _value = new LeadFixedOption { Id = _row.GetInt("Id"), Code = _row.GetText("Code"), Name = _row.GetText("Name") };
                    if (_row.GetText("List") == "Status") _options.Statuses.Add(_value); else _options.Types.Add(_value);
                }

                // Sales users (managers are sales users too); inactive ones only for the filters.
                _sqlQuery = new StringBuilder();
                _sqlQuery.Append(" SELECT PublicId, CONCAT(FirstName, N' ', LastName) AS Name, Role, CAST(CASE WHEN Status = 'Active' THEN 1 ELSE 0 END AS BIT) AS IsActive ");
                _sqlQuery.Append(" FROM dbo.SalesUsers WHERE IsDeleted = 0 ");
                _sqlQuery.Append(" ORDER BY FirstName, LastName ");
                _options.SalesUsers = (await Read(_sqlQuery.ToString())).MapRows(_row => new SalesUserOption
                {
                    Id = _row.GetGuid("PublicId"), Name = _row.GetText("Name"), Role = _row.GetText("Role"), IsActive = _row.GetBool("IsActive")
                });
                _functionReturn = new FunctionReturn { MethodName = _methodName };
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                _options = null;
                _functionReturn = ApplicationCommonFunctions.SystemError(_methodName);
            }

            return (_options, _functionReturn);
        }

        public async Task<(LeadDto lead, IFunctionReturn functionReturn)> SaveLeadAsync(Guid? _id, HttpLeadPostParams _params, SalesUserContext _user, string _ipAddress, CancellationToken _ct = default)
        {
            #region Local Variables
            string _methodName = _id.HasValue ? "F:Lead:Update" : "F:Lead:Create";
            LeadDto _lead = null;
            IFunctionReturn _functionReturn = new FunctionReturn();
            LeadDto _before = null;
            Guid _companyId = default;
            List<SqlParameter> _parameters = null;
            List<string> _errors = null;
            Guid _savedId = default;
            LeadDto _saved = null;
            bool _isDone = false;
            #endregion

            try
            {
                _params ??= new HttpLeadPostParams();
                _before = null;
                if (_id.HasValue)
                {
                    // Edit: only the creator or their manager; the company stays as it is.
                    _before = await ReadOneAsync(_id.Value, _user, _ct);
                    if (_before == null)
                    {
                        _lead = null;
                        _functionReturn = NotFound(_methodName);
                        _isDone = true;
                    }
                    else
                    {
                        // A quotation was generated: the lead is locked while it waits and once it is an order (CanEdit is false then too).
                        if (_before.SaleId.HasValue || _before.QuoteStatus == "Pending")
                        {
                            _lead = null;
                            _functionReturn = Invalid(new List<string> { "This lead has a quotation or an order and can no longer be changed. Add a comment instead." }, _methodName);
                            _isDone = true;
                        }
                        else if (!_before.CanEdit)
                        {
                            _lead = null;
                            _functionReturn = Forbidden("Only the person who created this lead and their manager can change it.", _methodName);
                            _isDone = true;
                        }
                        else if (_params.CustomerId.HasValue && _params.CustomerId != _before.CompanyId)
                        {
                            _lead = null;
                            _functionReturn = Invalid(new List<string> { "The company of a lead cannot be changed." }, _methodName);
                            _isDone = true;
                        }
                        else
                        {
                            _companyId = _before.CompanyId;
                        }
                    }
                }
                else if (!_params.CustomerId.HasValue || _params.CustomerId == Guid.Empty)
                {
                    _lead = null;
                    _functionReturn = Invalid(new List<string> { "Choose the company, or add a new one." }, _methodName);
                    _isDone = true;
                }
                else
                {
                    _companyId = _params.CustomerId.Value;
                }

                if (_isDone == false)
                {
                    FillHidden(_params, _before, _user);
                    (_parameters, _errors) = Prepare(_params, _companyId);
                    if (_errors.Count > 0)
                    {
                        _lead = null;
                        _functionReturn = Invalid(_errors, _methodName);
                    }
                    else
                    {
                        _parameters.Insert(0, P("@LeadPublicId", _id));
                        _parameters.Insert(1, P("@ActorSalesUserId", _user.Id));
                        try
                        {
                            _savedId = await _databaseFunctions.ExecuteProcedureScalarAsync<Guid>(SP.LeadSave, _parameters, _ct);
                        }
                        catch (AppException ex)
                        {
                            _lead = null;
                            _functionReturn = FunctionReturn.Fail(ex.MessageType, ex.Message, ex.HttpStatusCode, _methodName);
                            _isDone = true;
                        }

                        if (_isDone == false)
                        {
                            _saved = await ReadOneAsync(_savedId, _user, _ct);
                            await SalesAudit.LogAsync(_databaseFunctions, _loggerFunctions, _id.HasValue ? "UpdateLead" : "CreateLead", "Lead", _savedId, _user,
                                _id.HasValue ? new { Before = AuditOf(_before), After = AuditOf(_saved) } : AuditOf(_saved), _ipAddress, _ct);
                            _lead = _saved;
                            _functionReturn = new FunctionReturn
                            {
                                MethodName = _methodName,
                                HttpStatusCode = _id.HasValue ? Constants.HttpStatusCodes.Ok : Constants.HttpStatusCodes.Created,
                                Message = new List<string> { _id.HasValue ? $"Lead {_saved.LeadNumber} saved." : $"Lead {_saved.LeadNumber} added." }
                            };
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                _lead = null;
                _functionReturn = ApplicationCommonFunctions.SystemError(_methodName);
            }

            return (_lead, _functionReturn);
        }

        public async Task<IFunctionReturn> DeleteLeadAsync(Guid _id, SalesUserContext _user, string _ipAddress, CancellationToken _ct = default)
        {
            #region Local Variables
            string _methodName = "F:Lead:Delete";
            IFunctionReturn _functionReturn = new FunctionReturn();
            LeadDto _lead = null;
            bool _isDone = false;
            #endregion

            try
            {
                _lead = await ReadOneAsync(_id, _user, _ct);
                if (_lead == null)
                {
                    _functionReturn = NotFound(_methodName);
                }
                else if (!_lead.CanDelete)
                {
                    _functionReturn = Forbidden("Only sales managers can delete leads: their own and their team's.", _methodName);
                }
                else
                {
                    try
                    {
                        await _databaseFunctions.ExecuteProcedureScalarAsync<Guid>(SP.LeadDelete, new[] { P("@LeadPublicId", _id), P("@ActorSalesUserId", _user.Id) }, _ct);
                    }
                    catch (AppException ex)
                    {
                        _functionReturn = FunctionReturn.Fail(ex.MessageType, ex.Message, ex.HttpStatusCode, _methodName);
                        _isDone = true;
                    }
                    if (_isDone == false)
                    {
                        await SalesAudit.LogAsync(_databaseFunctions, _loggerFunctions, "DeleteLead", "Lead", _id, _user, AuditOf(_lead), _ipAddress, _ct);
                        _functionReturn = new FunctionReturn { MethodName = _methodName, Message = new List<string> { $"Lead {_lead.LeadNumber} deleted." } };
                    }
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                _functionReturn = ApplicationCommonFunctions.SystemError(_methodName);
            }

            return _functionReturn;
        }

        public async Task<(PagedResult<LeadCommentDto> result, IFunctionReturn functionReturn)> GetCommentsAsync(Guid _id, HttpPaging _paging, SalesUserContext _user, CancellationToken _ct = default)
        {
            #region Local Variables
            string _methodName = "F:Lead:GetComments";
            PagedResult<LeadCommentDto> _result = null;
            IFunctionReturn _functionReturn = new FunctionReturn();
            PaginationParams _p = null;
            SqlParameter _totalCount = null;
            DataTable _dataTable = null;
            #endregion

            try
            {
                // Only for a lead this person sees (theirs, or their team's for a manager).
                if (await ReadOneAsync(_id, _user, _ct) == null)
                {
                    _result = null;
                    _functionReturn = NotFound(_methodName);
                }
                else
                {
                    _p = new Pagination().GetPagingParams(_paging ?? new HttpPaging { PageSize = 10 }, new[] { "newest" }, "newest");
                    _totalCount = IntOut("@TotalCount");
                    (_functionReturn, _dataTable) = await _databaseFunctions.ExecuteProcedureDataTableAsync(SP.LeadCommentGetPaged, new[]
                    {
                        P("@LeadPublicId", _id), P("@Offset", _p.Offset), P("@PageSize", _p.PageSize), _totalCount
                    }, _methodName, _ct);
                    if (_functionReturn.Status == false)
                    {
                        _result = null;
                    }
                    else
                    {
                        _result = new PagedResult<LeadCommentDto>
                        {
                            Items = _dataTable.MapRows(_row => new LeadCommentDto
                            {
                                Id = _row.GetLong("Id"), Comment = _row.GetText("Comment"), ById = _row.GetGuid("ByPublicId"),
                                ByName = _row.GetText("ByName"), CreatedAtUtc = _row.GetUtc("CreatedAtUtc")
                            }),
                            Page = _p.Page,
                            PageSize = _p.PageSize,
                            TotalCount = OutInt(_totalCount)
                        };
                    }
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                _result = null;
                _functionReturn = ApplicationCommonFunctions.SystemError(_methodName);
            }

            return (_result, _functionReturn);
        }

        public async Task<(LeadCommentDto comment, IFunctionReturn functionReturn)> AddCommentAsync(Guid _id, HttpLeadCommentPostParams _params, SalesUserContext _user, string _ipAddress, CancellationToken _ct = default)
        {
            #region Local Variables
            string _methodName = "F:Lead:AddComment";
            LeadCommentDto _returnComment = null;
            IFunctionReturn _functionReturn = new FunctionReturn();
            string _comment = null;
            long _commentId = 0;
            bool _isDone = false;
            #endregion

            try
            {
                _comment = Clean(_params?.Comment?.Replace("\r\n", "\n"));
                if (_comment == null)
                {
                    _returnComment = null;
                    _functionReturn = Invalid(new List<string> { "Write a comment." }, _methodName);
                }
                else if (_comment.Length > MaxTextLength)
                {
                    _returnComment = null;
                    _functionReturn = Invalid(new List<string> { $"A comment must be {MaxTextLength} characters or fewer." }, _methodName);
                }
                else if (await ReadOneAsync(_id, _user, _ct) == null)
                {
                    _returnComment = null;
                    _functionReturn = NotFound(_methodName);
                }
                else
                {
                    try
                    {
                        _commentId = await _databaseFunctions.ExecuteProcedureScalarAsync<long>(SP.LeadCommentAdd, new[]
                        {
                            P("@LeadPublicId", _id), P("@ActorSalesUserId", _user.Id), P("@Comment", _comment)
                        }, _ct);
                    }
                    catch (AppException ex)
                    {
                        _returnComment = null;
                        _functionReturn = FunctionReturn.Fail(ex.MessageType, ex.Message, ex.HttpStatusCode, _methodName);
                        _isDone = true;
                    }
                    if (_isDone == false)
                    {
                        await SalesAudit.LogAsync(_databaseFunctions, _loggerFunctions, "CommentLead", "Lead", _id, _user, new { CommentId = _commentId, Comment = _comment }, _ipAddress, _ct);
                        _returnComment = new LeadCommentDto { Id = _commentId, Comment = _comment, ById = _user.PublicId, ByName = _user.Name, CreatedAtUtc = DateTime.UtcNow };
                        _functionReturn = new FunctionReturn { MethodName = _methodName, HttpStatusCode = Constants.HttpStatusCodes.Created, Message = new List<string> { "Comment posted." } };
                    }
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                _returnComment = null;
                _functionReturn = ApplicationCommonFunctions.SystemError(_methodName);
            }

            return (_returnComment, _functionReturn);
        }

        public async Task<(PagedResult<LeadUpdateDto> result, IFunctionReturn functionReturn)> GetUpdatesAsync(Guid _id, HttpPaging _paging, SalesUserContext _user, CancellationToken _ct = default)
        {
            #region Local Variables
            string _methodName = "F:Lead:GetUpdates";
            PagedResult<LeadUpdateDto> _result = null;
            IFunctionReturn _functionReturn = new FunctionReturn();
            PaginationParams _p = null;
            SqlParameter _totalCount = null;
            DataTable _dataTable = null;
            #endregion

            try
            {
                if (await ReadOneAsync(_id, _user, _ct) == null)
                {
                    _result = null;
                    _functionReturn = NotFound(_methodName);
                }
                else
                {
                    _p = new Pagination().GetPagingParams(_paging ?? new HttpPaging(), new[] { "newest" }, "newest");
                    _totalCount = IntOut("@TotalCount");
                    (_functionReturn, _dataTable) = await _databaseFunctions.ExecuteProcedureDataTableAsync(SP.LeadUpdateGetPaged, new[]
                    {
                        P("@LeadPublicId", _id), P("@Offset", _p.Offset), P("@PageSize", _p.PageSize), _totalCount
                    }, _methodName, _ct);
                    if (_functionReturn.Status == false)
                    {
                        _result = null;
                    }
                    else
                    {
                        _result = new PagedResult<LeadUpdateDto>
                        {
                            Items = _dataTable.MapRows(_row => new LeadUpdateDto
                            {
                                Id = _row.GetLong("Id"), Kind = _row.GetText("Kind"), Field = _row.GetText("Field"),
                                OldValue = _row.GetText("OldValue"), NewValue = _row.GetText("NewValue"),
                                ById = _row.GetGuid("ByPublicId"), ByName = _row.GetText("ByName"), CreatedAtUtc = _row.GetUtc("CreatedAtUtc")
                            }),
                            Page = _p.Page,
                            PageSize = _p.PageSize,
                            TotalCount = OutInt(_totalCount)
                        };
                    }
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                _result = null;
                _functionReturn = ApplicationCommonFunctions.SystemError(_methodName);
            }

            return (_result, _functionReturn);
        }

        public async Task<LeadDto> CreateForQuoteAsync(Guid _saleId, Guid _companyId, OrderContactParams _contact, SalesUserContext _user, string _ipAddress, CancellationToken _ct = default)
        {
            try
            {
                // A quotation saved with "No lead": a Self Working lead in Proposal (Won once the quotation is approved) for the same company and primary contact,
                // generated by and assigned to the person who saved it, dated today. Its other fields are filled in later (Edit).
                // Its product: the lead product with the same name as the quotation's price-list product (none when the Lead lists have no such name).
                (IFunctionReturn _productRead, DataTable _productTable) = await _databaseFunctions.ExecuteProcedureDataTableAsync(SP.LeadProductForSale,
                    new[] { P("@SalePublicId", _saleId) }, "F:Lead:CreateForQuote", _ct);
                DataRow _productRow = _productRead.Status ? _productTable.FirstRow() : null;
                var _params = new HttpLeadPostParams
                {
                    CustomerId = _companyId,
                    ProductIds = _productRow == null ? null : new List<int> { _productRow.GetInt("Id") },
                    ClientName = _contact?.Name, ClientDesignation = _contact?.Designation, ClientEmail = _contact?.Email, ClientPhone = _contact?.Phone,
                    StatusId = LeadStatusProposal, TypeId = LeadTypeSelfWorking,
                    GeneratedById = _user.PublicId, AssignedId = _user.PublicId,
                    LeadDate = DateOnly.FromDateTime(DateTime.UtcNow.AddMinutes(330)),
                    Remarks = "Created automatically when the quotation was saved without a lead."
                };
                (LeadDto _lead, IFunctionReturn _functionReturn) = await SaveLeadAsync(null, _params, _user, _ipAddress, _ct);
                if (!_functionReturn.Status || _lead == null)
                {
                    _loggerFunctions.Error("F:Lead:CreateForQuote", "Lead not created: " + string.Join(" ", _functionReturn.Message ?? new List<string>()));
                    return null;
                }
                // The quotation's lead, and "View All Updates" says the quotation was generated.
                StringBuilder _sqlQuery = new StringBuilder();
                _sqlQuery.Append(" UPDATE s SET QuoteLeadId = l.Id FROM dbo.Sales s JOIN dbo.Leads l ON l.PublicId = @lead ");
                _sqlQuery.Append(" WHERE s.PublicId = @sale AND s.QuoteStatus IS NOT NULL AND s.QuoteLeadId IS NULL; ");
                _sqlQuery.Append(" IF @@ROWCOUNT > 0 ");
                _sqlQuery.Append("     INSERT dbo.LeadUpdates (LeadId, Kind, Field, NewValue, SalesUserId) ");
                _sqlQuery.Append("     SELECT l.Id, 'Quote', N'Generated', s.QuoteNumber, @actor FROM dbo.Leads l JOIN dbo.Sales s ON s.PublicId = @sale WHERE l.PublicId = @lead; ");
                await _databaseFunctions.ExecuteNonQueryAsync(_sqlQuery.ToString(), new[] { P("@lead", _lead.Id), P("@sale", _saleId), P("@actor", _user.Id) }, _ct);
                return await ReadOneAsync(_lead.Id, _user, _ct);
            }
            catch (Exception ex)
            {
                // The quotation is saved either way.
                _loggerFunctions.Error("F:Lead:CreateForQuote", ex.Message, ex);
                return null;
            }
        }
    }
}
