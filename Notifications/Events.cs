using AddisEats.Api.Jobs;

namespace AddisEats.Api.Notifications;

public record OrderPlaced(int OrderId);

public interface IEventHandler<in TEvent>
{
    Task HandleAsync(TEvent e, CancellationToken ct);
}

public interface IEventBus
{
    void Raise<TEvent>(TEvent e);
}

// Raise no longer runs anything. It only enqueues, then returns: the Day 65 rule, implemented.
public class InProcessEventBus : IEventBus
{
    private readonly IJobQueue _queue;
    private readonly ILogger<InProcessEventBus> _logger;

    public InProcessEventBus(IJobQueue queue, ILogger<InProcessEventBus> logger)
    {
        _queue = queue;
        _logger = logger;
    }

    public void Raise<TEvent>(TEvent e)
    {
        var name = typeof(TEvent).Name;

        // The job receives the worker's scope and the worker's token (not the request's).
        var job = new Job(name, async (services, ct) =>
        {
            foreach (var handler in services.GetServices<IEventHandler<TEvent>>())
            {
                try
                {
                    await handler.HandleAsync(e, ct);
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    throw;   // shutdown: let the worker log it
                }
                catch (Exception ex)
                {
                    // One failing handler must not stop the others.
                    _logger.LogError(ex, "{Handler} failed for {Event}", handler.GetType().Name, name);
                }
            }
        });

        if (!_queue.TryEnqueue(job))
        {
            _logger.LogWarning("Job queue is full; {Event} was dropped", name);
        }
    }
}