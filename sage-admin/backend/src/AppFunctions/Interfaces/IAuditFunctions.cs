using System.Threading;
using System.Threading.Tasks;

namespace SageAdminApi.AppFunctions.Interfaces
{
    public interface IAuditFunctions
    {
        /// <summary>Append one row to dbo.AuditLogs. oldValues/newValues are serialized to JSON (or null).</summary>
        Task LogAsync(long? _actorUserId, string _action, string _entityType, string _entityId, object _oldValues, object _newValues, string _ipAddress, CancellationToken _ct = default);
    }
}
