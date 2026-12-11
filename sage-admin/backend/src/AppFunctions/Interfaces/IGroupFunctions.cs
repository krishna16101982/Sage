using System;
using System.Threading;
using System.Threading.Tasks;
using SageAdminApi.Models;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageCommonLib.Models.Interfaces;
using SageCommonLib.Models.Paging;

namespace SageAdminApi.AppFunctions.Interfaces
{
    public interface IGroupFunctions
    {
        Task<(PagedResult<GroupDto> result, IFunctionReturn functionReturn)> GetGroupsAsync(GroupFilter _filter, CancellationToken _ct = default);
        Task<(GroupDetailDto group, IFunctionReturn functionReturn)> GetGroupAsync(Guid _id, CancellationToken _ct = default);
        Task<(GroupDto group, IFunctionReturn functionReturn)> CreateGroupAsync(HttpGroupPostParams _params, long? _actorUserId, string _ipAddress, CancellationToken _ct = default);
        Task<(GroupDto group, IFunctionReturn functionReturn)> UpdateGroupAsync(Guid _id, HttpGroupPutParams _params, long? _actorUserId, string _ipAddress, CancellationToken _ct = default);
        Task<IFunctionReturn> DeleteGroupAsync(Guid _id, long? _actorUserId, string _ipAddress, CancellationToken _ct = default);
        Task<(GroupDetailDto group, IFunctionReturn functionReturn)> SetGroupPermissionsAsync(Guid _id, HttpGroupPermissionsPutParams _params, long? _actorUserId, string _ipAddress, CancellationToken _ct = default);
    }
}
