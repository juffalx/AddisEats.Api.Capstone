using System.Threading.Channels;

namespace AddisEats.Api.Jobs;

public class JobQueue : IJobQueue
{
    private readonly Channel<Job> _channel = Channel.CreateBounded<Job>(
        new BoundedChannelOptions(1000)
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleReader = true
        });

    public int Pending => _channel.Reader.Count;

    public bool TryEnqueue(Job job) => _channel.Writer.TryWrite(job);

    public IAsyncEnumerable<Job> ReadAllAsync(CancellationToken ct) =>
        _channel.Reader.ReadAllAsync(ct);
}