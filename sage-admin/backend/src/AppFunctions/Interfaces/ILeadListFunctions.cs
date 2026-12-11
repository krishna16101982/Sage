using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SageAdminApi.Models;
using SageAdminApi.Models.HttpPost;
using SageCommonLib.Models.Interfaces;

namespace SageAdminApi.AppFunctions.Interfaces
{
    /// <summary>Order form lists (dbo.MasterValues).</summary>
    /// <summary>Lead lists of the User Panel's lead form: products, lead sources, billing cycles (one table each).</summary>
    public interface ILeadListFunctions
    {
        Task<(List<LeadList> lists, IFunctionReturn functionReturn)> GetListsAsync(CancellationToken _ct = default);
        /// <summary>Adds (_id null) or changes one value of the list named in _params.</summary>
        Task<(LeadListValueDto value, IFunctionReturn functionReturn)> SaveAsync(int? _id, HttpLeadListValuePostParams _params, long? _actorUserId, string _ipAddress, CancellationToken _ct = default);
    }
}
