using System.Text;
using AddisEats.Api.Common;

namespace AddisEats.Api.Notifications;

public class FileEmailSender : IEmailSender
{
    private readonly string _outbox;

    public FileEmailSender(IWebHostEnvironment env)
    {
        _outbox = Path.Combine(env.ContentRootPath, "outbox");
        Directory.CreateDirectory(_outbox);
    }

    public async Task<Result<string>> SendAsync(EmailMessage message, CancellationToken ct)
    {
        if (!message.To.EndsWith("@example.com", StringComparison.OrdinalIgnoreCase))
        {
            return Result<string>.Fail(
                "EMAIL_ADDRESS_REJECTED",
                "Only example.com addresses are allowed in development.",
                400);
        }

        var id = Guid.NewGuid().ToString("N");
        var boundary = $"boundary-{id}";

        var sb = new StringBuilder();
        sb.AppendLine("From: Addis Eats <orders@example.com>");
        sb.AppendLine($"To: {message.To}");
        sb.AppendLine($"Subject: {message.Subject}");
        sb.AppendLine($"Message-Id: <{id}@example.com>");
        sb.AppendLine("MIME-Version: 1.0");
        sb.AppendLine($"Content-Type: multipart/alternative; boundary=\"{boundary}\"");
        sb.AppendLine();
        sb.AppendLine($"--{boundary}");
        sb.AppendLine("Content-Type: text/plain; charset=utf-8");
        sb.AppendLine();
        sb.AppendLine(message.TextBody);
        sb.AppendLine($"--{boundary}");
        sb.AppendLine("Content-Type: text/html; charset=utf-8");
        sb.AppendLine();
        sb.AppendLine(message.HtmlBody);
        sb.AppendLine($"--{boundary}--");

        var path = Path.Combine(_outbox, $"{DateTime.UtcNow:yyyyMMdd-HHmmss}-{id[..8]}.eml");
        await File.WriteAllTextAsync(path, sb.ToString(), new UTF8Encoding(false), ct);

        return Result<string>.Ok(id);
    }
}