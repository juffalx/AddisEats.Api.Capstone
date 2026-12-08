using AddisEats.Api.Common;

namespace AddisEats.Api.Notifications;

public interface IEmailSender
{
    Task<Result<string>> SendAsync(EmailMessage message, CancellationToken ct);
}