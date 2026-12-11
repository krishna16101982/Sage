using System;
using System.Threading;
using System.Threading.Tasks;

namespace SageAdminApi.AppFunctions.Interfaces
{
    public interface IPasswordResetNotifier
    {
        /// <summary>Deliver the reset token to the user (email in production). Must not throw for delivery problems.</summary>
        Task SendAsync(string _email, string _firstName, string _rawToken, DateTime _expiresAtUtc, CancellationToken _ct = default);
    }
}
