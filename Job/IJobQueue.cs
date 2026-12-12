namespace AddisEats.Api.Jobs;

public record Job(
    string Name, 
    Func<IServiceProvider, 
    CancellationToken, 
    Task> Work
    );

public interface IJobQueue
{
    bool TryEnqueue(Job job);
    IAsyncEnumerable<Job> ReadAllAsync(CancellationToken ct);
    int Pending { get; }
}