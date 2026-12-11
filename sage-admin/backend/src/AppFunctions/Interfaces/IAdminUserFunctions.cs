using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SageAdminApi.Models;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageCommonLib.Models.Interfaces;
using SageCommonLib.Models.Paging;

namespace SageAdminApi.AppFunctions.Interfaces
{
    public interface IAdminUserFunctions
    {
        Task<(PagedResult<AdminUserDto> result, IFunctionReturn functionReturn)> GetAdminUsersAsync(AdminUserFilter _filter, CancellationToken _ct = default);
        Task<(AdminUserDto user, IFunctionReturn functionReturn)> GetAdminUserAsync(Guid _id, CancellationToken _ct = default);
        Task<(List<GroupOption> groups, IFunctionReturn functionReturn)> GetGroupOptionsAsync(CancellationToken _ct = default);
        Task<(AdminUserDto user, IFunctionReturn functionReturn)> CreateAdminUserAsync(HttpAdminUserPostParams _params, long? _actorUserId, string _ipAddress, CancellationToken _ct = default);
        Task<(AdminUserDto user, IFunctionReturn functionReturn)> UpdateAdminUserAsync(Guid _id, HttpAdminUserPutParams _params, long? _actorUserId, string _ipAddress, CancellationToken _ct = default);
        Task<(AdminUserDto user, IFunctionReturn functionReturn)> SetStatusAsync(Guid _id, HttpUserStatusParams _params, long? _actorUserId, string _ipAddress, CancellationToken _ct = default);
        Task<IFunctionReturn> ResetPasswordAsync(Guid _id, HttpSalesUserPasswordParams _params, long? _actorUserId, string _ipAddress, CancellationToken _ct = default);
        /// <summary>My Profile: the signed-in admin (by PublicId) with recent activity.</summary>
        Task<(ProfileDto profile, IFunctionReturn functionReturn)> GetProfileAsync(Guid _id, CancellationToken _ct = default);
        Task<(ProfileDto profile, IFunctionReturn functionReturn)> UpdateProfileAsync(Guid _id, HttpProfilePutParams _params, long? _actorUserId, string _ipAddress, CancellationToken _ct = default);
    }
}
