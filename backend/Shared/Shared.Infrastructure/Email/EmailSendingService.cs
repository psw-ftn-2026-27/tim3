using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Shared.Infrastructure.Email;

// Sends the queued messages one by one for as long as the server runs.
public sealed class EmailSendingService : BackgroundService
{
    private readonly EmailQueue _queue;
    private readonly IEmailSender _sender;
    private readonly EmailOptions _options;
    private readonly ILogger<EmailSendingService> _logger;

    public EmailSendingService(EmailQueue queue, IEmailSender sender, IOptions<EmailOptions> options,
        ILogger<EmailSendingService> logger)
    {
        _queue = queue;
        _sender = sender;
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var message in _queue.ReadAllAsync(stoppingToken))
        {
            await SendWithRetriesAsync(message, stoppingToken);
        }
    }

    private async Task SendWithRetriesAsync(EmailMessage message, CancellationToken stoppingToken)
    {
        var delay = _options.RetryDelay;
        for (var attempt = 1; attempt <= _options.MaxAttempts; attempt++)
        {
            try
            {
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
                timeout.CancelAfter(_options.AttemptTimeout);
                await _sender.SendAsync(message, timeout.Token);
                return;
            }
            // Any failure is caught, so one bad message never stops the sending of the others.
            catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
            {
                if (attempt == _options.MaxAttempts)
                {
                    _logger.LogError(exception, "The message \"{Subject}\" was not sent after {Attempts} attempts.",
                        message.Subject, attempt);
                    return;
                }
                _logger.LogWarning("Attempt {Attempt} to send the message \"{Subject}\" failed.", attempt, message.Subject);
            }

            await Task.Delay(delay, stoppingToken);
            delay *= 2;
        }
    }
}
