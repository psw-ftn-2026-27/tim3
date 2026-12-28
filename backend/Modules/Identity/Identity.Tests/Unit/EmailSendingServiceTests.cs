using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Shared.Infrastructure.Email;
using Xunit;

namespace Identity.Tests.Unit;

public sealed class EmailSendingServiceTests
{
    private static readonly EmailMessage First = new("first@test.com", "First", "text");
    private static readonly EmailMessage Second = new("second@test.com", "Second", "text");

    [Fact]
    public async Task Message_that_fails_twice_is_sent_at_the_third_attempt()
    {
        var sender = new UnreliableSender(failures: 2);

        var attempts = await AttemptsUntilDeliveryAsync(sender, First);

        attempts.Should().Equal(First, First, First);
    }

    [Fact]
    public async Task Message_that_keeps_failing_is_given_up_and_the_next_one_is_sent()
    {
        var sender = new UnreliableSender(failures: 3);

        var attempts = await AttemptsUntilDeliveryAsync(sender, First, Second);

        attempts.Should().Equal(First, First, First, Second);
    }

    private static async Task<List<EmailMessage>> AttemptsUntilDeliveryAsync(UnreliableSender sender,
        params EmailMessage[] messages)
    {
        var options = Options.Create(new EmailOptions { MaxAttempts = 3, RetryDelay = TimeSpan.Zero });
        var queue = new EmailQueue(options, NullLogger<EmailQueue>.Instance);
        using var service = new EmailSendingService(queue, sender, options, NullLogger<EmailSendingService>.Instance);
        foreach (var message in messages)
        {
            queue.Enqueue(message);
        }

        await service.StartAsync(CancellationToken.None);
        await sender.Delivered.WaitAsync(TimeSpan.FromSeconds(5));
        await service.StopAsync(CancellationToken.None);

        return sender.Attempts;
    }

    // Fails the given number of times, then delivers.
    private sealed class UnreliableSender : IEmailSender
    {
        private readonly TaskCompletionSource _delivered = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly int _failures;

        public UnreliableSender(int failures)
        {
            _failures = failures;
        }

        public List<EmailMessage> Attempts { get; } = [];
        public Task Delivered => _delivered.Task;

        public Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
        {
            Attempts.Add(message);
            if (Attempts.Count <= _failures)
            {
                throw new InvalidOperationException("The mail server is not available.");
            }
            _delivered.SetResult();
            return Task.CompletedTask;
        }
    }
}
