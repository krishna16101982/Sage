using System;
using System.Data;
using System.Threading;
using System.Threading.Tasks;
using SageAdminApi.AppFunctions.Interfaces;
using SageAdminApi.AppValidations;
using SageAdminApi.Models;
using SageAdminApi.Models.Filter;
using SageCommonLib.AppFunctions;
using SageCommonLib.AppFunctions.Interfaces;
using SageCommonLib.AppValidations;
using SageCommonLib.Models;
using SageCommonLib.Models.Interfaces;
using SageCommonLib.Models.Paging;
using SP = SageAdminApi.Globals.ApplicationDatabaseConstants.StoredProcedures;
using static SageCommonLib.AppFunctions.Sql;

namespace SageAdminApi.AppFunctions
{
    /// <summary>
    /// Admin Panel > Sales > Leads: every sales user's leads (not deleted), read-only. Paging, filters and sorting happen in
    /// dbo.usp_Lead_GetPaged (@SeeAll = 1, no actor), the same procedure as the User Panel's Lead Records.
    /// </summary>
    public class AdminLeadFunctions : IAdminLeadFunctions
    {
        private static readonly string[] SortKeys = { "leadNumber", "leadDate", "company", "revenue", "aging" };

        private readonly ILoggerFunctions _loggerFunctions;
        private readonly IDatabaseFunctions _databaseFunctions;

        public AdminLeadFunctions(ILoggerFunctions __loggerFunctions, IDatabaseFunctions __databaseFunctions)
        {
            _loggerFunctions = __loggerFunctions;
            _databaseFunctions = __databaseFunctions;
        }

        private static AdminLeadDto Map(DataRow _row) => new AdminLeadDto
        {
            Id = _row.GetGuid("PublicId"),
            LeadNumber = _row.GetText("LeadNumber"),
            CompanyId = _row.GetGuid("CustomerPublicId"),
            CompanyName = _row.GetText("CompanyName"),
            ClientName = _row.GetText("ClientName"),
            ClientEmail = _row.GetText("ClientEmail"),
            ClientPhone = _row.GetText("ClientPhone"),
            ProductNames = _row.GetText("ProductNames"),
            SourceName = _row.GetText("SourceName"),
            Requirement = _row.GetText("Requirement"),
            StatusCode = _row.GetText("StatusCode"),
            StatusName = _row.GetText("StatusName"),
            TypeName = _row.GetText("TypeName"),
            GeneratedByName = _row.GetText("GeneratedByName"),
            AssignedName = _row.GetText("AssignedName"),
            CreatedByName = _row.GetText("CreatedByName"),
            MonthlyExpectedRevenue = _row.GetNullableDecimal("MonthlyExpectedRevenue"),
            NextFollowUpDate = _row.GetNullableDate("NextFollowUpDate"),
            LeadDate = _row.GetDate("LeadDate"),
            ClosingDate = _row.GetNullableDate("ClosingDate"),
            AgingDays = _row.GetInt("AgingDays"),
            SaleId = _row.GetNullableGuid("SalePublicId"),
            SaleNumber = _row.GetText("SaleNumber"),
            QuoteId = _row.GetNullableGuid("QuotePublicId"),
            QuoteNumber = _row.GetText("QuoteNumber"),
            QuoteStatus = _row.GetText("QuoteStatus"),
            CreatedAtUtc = _row.GetUtc("CreatedAtUtc"),
            UpdatedAtUtc = _row.GetNullableUtc("UpdatedAtUtc")
        };

        public async Task<(PagedResult<AdminLeadDto> result, IFunctionReturn functionReturn)> GetLeadsAsync(AdminLeadFilter _filter, CancellationToken _ct = default)
        {
            string _methodName = "F:AdminLead:GetLeads";
            try
            {
                _filter ??= new AdminLeadFilter();
                PaginationParams _paging = new Pagination().GetPagingParams(_filter, SortKeys, "leadNumber");
                string _search = string.IsNullOrWhiteSpace(_filter.Search) ? null : "%" + _filter.Search.Trim().EscapeLike() + "%";
                var _totalCount = IntOut("@TotalCount");

                (IFunctionReturn _functionReturn, DataTable _dataTable) = await _databaseFunctions.ExecuteProcedureDataTableAsync(SP.LeadGetPaged, new[]
                {
                    P("@ActorSalesUserId", null), P("@SeeAll", true), P("@Search", _search), P("@StatusId", _filter.StatusId),
                    P("@ProductId", _filter.ProductId), P("@AssignedPublicId", _filter.AssignedId), P("@GeneratedByPublicId", _filter.GeneratedById),
                    Date("@From", _filter.From), Date("@To", _filter.To),
                    P("@SortBy", _paging.SortBy), P("@SortDirection", _paging.SortDirection), P("@Offset", _paging.Offset), P("@PageSize", _paging.PageSize),
                    _totalCount
                }, _methodName, _ct);
                if (!_functionReturn.Status) return (null, _functionReturn);

                return (new PagedResult<AdminLeadDto>
                {
                    Items = _dataTable.MapRows(Map),
                    Page = _paging.Page,
                    PageSize = _paging.PageSize,
                    TotalCount = OutInt(_totalCount)
                }, _functionReturn);
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                return (null, ApplicationCommonFunctions.SystemError(_methodName));
            }
        }

        public async Task<(AdminLeadOptions options, IFunctionReturn functionReturn)> GetOptionsAsync(CancellationToken _ct = default)
        {
            string _methodName = "F:AdminLead:GetOptions";
            try
            {
                // Fixed SQL, no input. Every product (turned-off ones too: old leads use them) and every sales user.
                const string _sql =
                    " SELECT 'Status' AS List, CAST(Id AS VARCHAR(40)) AS Id, Name, CAST(1 AS BIT) AS IsActive, SortOrder, CAST(NULL AS NVARCHAR(200)) AS SortName FROM dbo.LeadStatuses " +
                    " UNION ALL SELECT 'Product', CAST(Id AS VARCHAR(40)), Name, IsActive, SortOrder, Name FROM dbo.LeadProducts " +
                    " UNION ALL SELECT 'SalesUser', CAST(PublicId AS VARCHAR(40)), CONCAT(FirstName, N' ', LastName), " +
                    "        CAST(CASE WHEN Status = 'Active' THEN 1 ELSE 0 END AS BIT), 0, CONCAT(FirstName, N' ', LastName) FROM dbo.SalesUsers WHERE IsDeleted = 0 " +
                    " ORDER BY List, SortOrder, SortName ";
                (IFunctionReturn _functionReturn, DataTable _dataTable) = await _databaseFunctions.ExecuteSelectDataTableAsync(_sql, null, _methodName, _ct);
                if (!_functionReturn.Status) return (null, _functionReturn);

                var _options = new AdminLeadOptions();
                foreach (DataRow _row in _dataTable.Rows)
                {
                    var _option = new AdminLeadOption { Id = _row.GetText("Id").ToLowerInvariant(), Name = _row.GetText("Name"), IsActive = _row.GetBool("IsActive") };
                    switch (_row.GetText("List"))
                    {
                        case "Status": _options.Statuses.Add(_option); break;
                        case "Product": _options.Products.Add(_option); break;
                        case "SalesUser": _options.SalesUsers.Add(_option); break;
                    }
                }
                return (_options, _functionReturn);
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                return (null, ApplicationCommonFunctions.SystemError(_methodName));
            }
        }
    }
}
