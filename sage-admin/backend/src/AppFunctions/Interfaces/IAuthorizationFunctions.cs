using System;
using System.Threading;
using System.Threading.Tasks;

namespace SageAdminApi.AppFunctions.Interfaces
{
    public interface IAuthorizationFunctions
    {
        /// <summary>True when the user is an active Super Admin or holds the permission through an active group (always read from SQL).</summary>
        Task<bool> HasPermissionAsync(Guid _userPublicId, string _permissionCode, CancellationToken _ct = default);
        /// <summary>Internal user id for audit trails (null when unknown).</summary>
        Task<long?> GetUserIdAsync(Guid _userPublicId, CancellationToken _ct = default);
    }
}
