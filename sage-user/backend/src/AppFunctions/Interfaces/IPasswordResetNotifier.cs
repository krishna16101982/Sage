using System;
using System.Threading;
using System.Threading.Tasks;

namespace SageUserApi.AppFunctions.Interfaces
{
    /// <summary>Delivers a reset link (email when configured, otherwise the log in Development). Must not throw for delivery problems.</summary>
    public interface IPasswordResetNotifier
    {
        Task SendAsync(string _email, string _firstName, string _rawToken, DateTime _expiresAtUtc, CancellationToken _ct = default);
    }
}
