using System;
using System.Threading;
using System.Threading.Tasks;
using SageUserApi.Models;

namespace SageUserApi.AppFunctions.Interfaces
{
    public interface ISalesUserContextFunctions
    {
        /// <summary>The active sales user with this public id, or null.</summary>
        Task<SalesUserContext> GetAsync(Guid _publicId, CancellationToken _ct = default);
    }
}
