using System;
using System.Threading;
using System.Threading.Tasks;
using SageAdminApi.Models;
using SageCommonLib.Models.Interfaces;

namespace SageAdminApi.AppFunctions.Interfaces
{
    /// <summary>The Admin dashboard's lead figures.</summary>
    public interface ILeadSummaryFunctions
    {
        /// <summary>Every lead (_salesUserId null), or the leads one sales user created, generated or is assigned to.</summary>
        Task<(LeadSummary summary, IFunctionReturn functionReturn)> GetSummaryAsync(Guid? _salesUserId, CancellationToken _ct = default);
    }
}
