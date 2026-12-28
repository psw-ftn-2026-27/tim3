using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Shared.Infrastructure.Email;

// For tests, and for development without Mailpit: each message becomes a text file to open and read.
internal sealed class FolderEmailSender : IEmailSender
{
    private readonly string _folderPath;

    public FolderEmailSender(IOptions<EmailOptions> options, IHostEnvironment environment)
    {
        _folderPath = Path.GetFullPath(options.Value.FolderPath, environment.ContentRootPath);
    }

    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(_folderPath);
        var fileName = $"{DateTime.UtcNow:yyyyMMdd-HHmmss}-{Guid.NewGuid():N}.txt";
        var content = $"To: {message.Recipient}\nSubject: {message.Subject}\n\n{message.Body}\n";
        await File.WriteAllTextAsync(Path.Combine(_folderPath, fileName), content, cancellationToken);
    }
}
