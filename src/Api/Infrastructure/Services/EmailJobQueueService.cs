using System.Threading.Channels;
using MailKit.Net.Smtp;

namespace AuthService.Api.Infrastructure.Services;

public interface IEmailJobQueueService
{
    ValueTask QueueAsync(Func<SmtpClient, CancellationToken, Task> workItem);
    IAsyncEnumerable<Func<SmtpClient, CancellationToken, Task>> ReadAllAsync(CancellationToken cancellationToken);
    // ValueTask<Func<SmtpClient, CancellationToken, Task>> DequeueAsync(CancellationToken cancellationToken);
}

public class EmailJobQueueService : IEmailJobQueueService
{
    private readonly Channel<Func<SmtpClient, CancellationToken, Task>> _queue;

    public EmailJobQueueService()
    {
        var options = new BoundedChannelOptions(100)
        {
            FullMode = BoundedChannelFullMode.Wait
        };

        _queue = Channel.CreateBounded<Func<SmtpClient, CancellationToken, Task>>(options);
    }

    public async ValueTask QueueAsync(Func<SmtpClient, CancellationToken, Task> workItem)
    {
        if (workItem == null)
            throw new ArgumentNullException(nameof(workItem));

        await _queue.Writer.WriteAsync(workItem);
    }

    public IAsyncEnumerable<Func<SmtpClient, CancellationToken, Task>> ReadAllAsync(CancellationToken cancellationToken)
    {
        return _queue.Reader.ReadAllAsync(cancellationToken);
    }

    // public async ValueTask<Func<SmtpClient, CancellationToken, Task>> DequeueAsync(CancellationToken cancellationToken)
    // {
    //     return await _queue.Reader.ReadAsync(cancellationToken);
    // }
}
