using AddisEats.Api.Services.FileStorage;
using AddisEats.Data;

namespace AddisEats.Api.Jobs;

public class OrphanedFileSweeper : BackgroundService
{
    private readonly IServiceScopeFactory _scopes;
    private readonly ILogger<OrphanedFileSweeper> _logger;
    private readonly TimeSpan _interval;
    private readonly TimeSpan _minAge;

    public OrphanedFileSweeper(
        IServiceScopeFactory scopes, IConfiguration config, ILogger<OrphanedFileSweeper> logger)
    {
        _scopes = scopes;
        _logger = logger;

        _interval = TimeSpan.FromMinutes(config.GetValue("Jobs:SweepIntervalMinutes", 60));
        _minAge = TimeSpan.FromMinutes(config.GetValue("Jobs:SweepMinAgeMinutes", 60));
    }

    protected override async Task ExecuteAsync(CancellationToken stopping)
    {
        while (!stopping.IsCancellationRequested)
        {
            try
            {
                await SweepAsync(stopping);
            }
            catch (OperationCanceledException) when (stopping.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Sweep failed");
            }

            try
            {
                await Task.Delay(_interval, stopping);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    private async Task SweepAsync(CancellationToken ct)
    {
        using var scope = _scopes.CreateScope();
        var storage = scope.ServiceProvider.GetRequiredService<IFileStorage>();

        // Files still referenced by a restaurant.
        var referenced = Seed.allRestaurant
            .Select(r => r.MenuPhotoStoredName)
            .Where(n => !string.IsNullOrWhiteSpace(n))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var cutoff = DateTime.UtcNow - _minAge;
        var deleted = 0;

        foreach (var file in await storage.ListAsync(ct))
        {
            ct.ThrowIfCancellationRequested();

            if (referenced.Contains(file.Name) || file.LastWriteUtc > cutoff)
            {
                continue;
            }

            await storage.DeleteAsync(file.Name, ct);
            deleted++;
        }

        _logger.LogInformation("Orphan sweep finished: {Deleted} file(s) deleted", deleted);
    }
}