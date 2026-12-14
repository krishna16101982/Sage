using System;
using System.Threading;
using System.Threading.Tasks;
using SageAdminApi.AppFunctions;
using SageCommonLib.Models.Interfaces;
using SageCommonLib.Models.Paging;
using SageAdminApi.Models;

namespace SageAdminApi.AppFunctions.Interfaces
{
    public interface ISalesUserHistoryFunctions
    {
        /// <summary>Changes to sales users, newest first: one user (salesUserId) or everyone, one page at a time (dbo.usp_SalesUserHistory_GetPaged).</summary>
        Task<(PagedResult<SalesUserHistoryEntry> result, IFunctionReturn functionReturn)> GetHistoryAsync(Guid? _salesUserId, HttpPaging _paging, CancellationToken _ct = default);
    }
}
