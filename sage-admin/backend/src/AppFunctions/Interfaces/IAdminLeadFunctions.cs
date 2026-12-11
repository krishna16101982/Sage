using System;
using System.Threading;
using System.Threading.Tasks;
using SageAdminApi.Models;
using SageAdminApi.Models.Filter;
using SageCommonLib.Models.Interfaces;
using SageCommonLib.Models.Paging;

namespace SageAdminApi.AppFunctions.Interfaces
{
    /// <summary>Admin Panel > Sales > Leads: every sales user's leads, read-only.</summary>
    public interface IAdminLeadFunctions
    {
        /// <summary>One page of leads (dbo.usp_Lead_GetPaged with @SeeAll = 1).</summary>
        Task<(PagedResult<AdminLeadDto> result, IFunctionReturn functionReturn)> GetLeadsAsync(AdminLeadFilter _filter, CancellationToken _ct = default);

        /// <summary>Statuses, products and sales users for the filters.</summary>
        Task<(AdminLeadOptions options, IFunctionReturn functionReturn)> GetOptionsAsync(CancellationToken _ct = default);
    }
}
