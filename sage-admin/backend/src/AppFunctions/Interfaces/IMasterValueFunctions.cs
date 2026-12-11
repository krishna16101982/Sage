using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SageAdminApi.Models;
using SageAdminApi.Models.HttpPost;
using SageCommonLib.Models.Interfaces;

namespace SageAdminApi.AppFunctions.Interfaces
{
    public interface IMasterValueFunctions
    {
        Task<(List<MasterList> lists, IFunctionReturn functionReturn)> GetListsAsync(CancellationToken _ct = default);
        /// <summary>Adds (_id null) or changes one value.</summary>
        Task<(MasterValueDto value, IFunctionReturn functionReturn)> SaveAsync(int? _id, HttpMasterValuePostParams _params, long? _actorUserId, string _ipAddress, CancellationToken _ct = default);
    }
}
