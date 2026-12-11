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
    public interface ISalesUserFunctions
    {
        Task<(PagedResult<SalesUserDto> result, IFunctionReturn functionReturn)> GetSalesUsersAsync(SalesUserFilter _filter, CancellationToken _ct = default);
        Task<(SalesUserDto user, IFunctionReturn functionReturn)> GetSalesUserAsync(Guid _id, CancellationToken _ct = default);
        Task<(List<SalesManagerOption> managers, IFunctionReturn functionReturn)> GetManagersAsync(CancellationToken _ct = default);
        Task<(SalesUserDto user, IFunctionReturn functionReturn)> CreateSalesUserAsync(HttpSalesUserPostParams _params, long? _actorUserId, string _ipAddress, CancellationToken _ct = default);
        Task<(SalesUserDto user, IFunctionReturn functionReturn)> UpdateSalesUserAsync(Guid _id, HttpSalesUserPutParams _params, long? _actorUserId, string _ipAddress, CancellationToken _ct = default);
        Task<(SalesUserDto user, IFunctionReturn functionReturn)> SetStatusAsync(Guid _id, HttpSalesUserStatusParams _params, long? _actorUserId, string _ipAddress, CancellationToken _ct = default);
        Task<IFunctionReturn> ResetPasswordAsync(Guid _id, HttpSalesUserPasswordParams _params, long? _actorUserId, string _ipAddress, CancellationToken _ct = default);
    }
}
