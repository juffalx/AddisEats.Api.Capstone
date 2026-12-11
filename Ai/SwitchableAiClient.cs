using AddisEats.Api.Common;
using Microsoft.Extensions.Options;

namespace AddisEats.Api.Ai;

public class SwitchableAiClient : IAiClient
{
    private readonly IOptionsMonitor<AiOptions> _options;
    private readonly IServiceProvider _services;

    public SwitchableAiClient(IOptionsMonitor<AiOptions> options, IServiceProvider services)
    {
        _options = options;
        _services = services;
    }

    public Task<Result<Classification>> ClassifyComplaintAsync(string text, CancellationToken ct)
    {
        IAiClient target = _options.CurrentValue.Enabled
            ? _services.GetRequiredService<HostedAiClient>()
            : _services.GetRequiredService<FakeAiClient>();

        return target.ClassifyComplaintAsync(text, ct);
    }
}