using System.Threading.Channels;
using SageCommonLib.Email;

namespace SageCommonLib.AppFunctions.Interfaces;

/// <summary>
/// Emails waiting to be sent. Requests only add to the queue, so they return at once and take the same time whether or
/// not an email is sent (a "forgot password" call does not reveal which addresses have an account).
/// </summary>
public interface IEmailQueue
{
    bool TryQueue(EmailMessage _message);
    ChannelReader<EmailMessage> Reader { get; }
}
