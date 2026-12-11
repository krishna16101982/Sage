using System.Threading;
using System.Threading.Tasks;
using SageCommonLib.Email;

namespace SageCommonLib.AppFunctions.Interfaces;

/// <summary>Delivers one email (SMTP in the app; tests swap in a fake).</summary>
public interface IEmailTransport
{
    Task SendAsync(EmailMessage _message, CancellationToken _ct = default);
}
