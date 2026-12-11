using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SageAdminApi.AppFunctions;
using SageAdminApi.Models;
using SageCommonLib.Models.Paging;
using SageAdminApi.Models.Filter;
using SageCommonLib.Models.Interfaces;

namespace SageAdminApi.AppFunctions.Interfaces
{
    /// <summary>Read-only sales reporting for the Admin Panel (sales are recorded in the User Panel).</summary>
    public interface ISalesReportFunctions
    {
        Task<(AdminSalesPage result, IFunctionReturn functionReturn)> GetSalesAsync(AdminSaleFilter _filter, CancellationToken _ct = default);
        Task<(AdminSaleDto sale, IFunctionReturn functionReturn)> GetSaleAsync(Guid _id, CancellationToken _ct = default);
        Task<(PagedResult<AdminSaleUpdateDto> result, IFunctionReturn functionReturn)> GetSaleUpdatesAsync(Guid _id, HttpPaging _paging, CancellationToken _ct = default);
        Task<(List<SalesSummaryRow> rows, IFunctionReturn functionReturn)> GetSummaryAsync(SalesSummaryFilter _filter, CancellationToken _ct = default);
        Task<(List<SellerOption> sellers, IFunctionReturn functionReturn)> GetSellersAsync(CancellationToken _ct = default);
        Task<(ExportFile file, IFunctionReturn functionReturn)> ExportSalesAsync(AdminSaleFilter _filter, long? _actorUserId, string _ipAddress, CancellationToken _ct = default);
        Task<(ExportFile file, IFunctionReturn functionReturn)> ExportSummaryAsync(SalesSummaryFilter _filter, long? _actorUserId, string _ipAddress, CancellationToken _ct = default);
    }
}
