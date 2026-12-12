using AddisEats.Api.Services.OrderService;

namespace AddisEats.Api.Jobs;

public class NotificationWorker : BackgroundService
{
    private readonly IJobQueue _queue;
    private readonly IServiceScopeFactory _scopes;   // singleton-safe, unlike scoped services
    private readonly ILogger<NotificationWorker> _logger;
    private readonly IOrderService _order;

    public NotificationWorker(
        IOrderService orders, IJobQueue queue, IServiceScopeFactory scopes, ILogger<NotificationWorker> logger)
    {
        _queue = queue;
        _scopes = scopes;
        _logger = logger;
        _order = orders;
    }

    protected override async Task ExecuteAsync(CancellationToken stopping)
    {
        _logger.LogInformation("NotificationWorker started");

        try
        {
            await foreach (var job in _queue.ReadAllAsync(stopping))
            {
                // Do not start what you cannot finish.
                if (stopping.IsCancellationRequested) break;

                await RunAsync(job, stopping);
            }
        }
        catch (OperationCanceledException) when (stopping.IsCancellationRequested)
        {
            // Normal shutdown.
        }

        // The number that justifies a durable queue.
        _logger.LogWarning("NotificationWorker stopping with {Pending} unprocessed job(s)", _queue.Pending);
    }

    private async Task RunAsync(Job job, CancellationToken ct)
    {
        try
        {
            // One scope per JOB: its scoped services belong to this job and die with it.
            using var scope = _scopes.CreateScope();
            await job.Work(scope.ServiceProvider, ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            _logger.LogWarning("Job {Job} was cancelled by shutdown", job.Name);
        }
        catch (Exception ex)
        {
            // Catch inside the loop. An exception that escapes ExecuteAsync stops the service silently.
            _logger.LogError(ex, "Job {Job} failed", job.Name);
        }
    }
}