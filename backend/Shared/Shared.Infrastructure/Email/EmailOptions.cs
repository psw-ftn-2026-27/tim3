namespace Shared.Infrastructure.Email;

public enum EmailDelivery
{
    Folder,
    Smtp
}

public sealed class EmailOptions
{
    public EmailDelivery Delivery { get; set; } = EmailDelivery.Smtp;

    // Used by Folder: where each message is written as one text file.
    public string FolderPath { get; set; } = "";

    public SmtpOptions Smtp { get; set; } = new();

    public int QueueCapacity { get; set; } = 1000;
    public int MaxAttempts { get; set; } = 3;
    public TimeSpan AttemptTimeout { get; set; } = TimeSpan.FromSeconds(30);

    // The pause before the second attempt; it doubles before each next one.
    public TimeSpan RetryDelay { get; set; } = TimeSpan.FromSeconds(5);
}

public sealed class SmtpOptions
{
    public string Host { get; set; } = "";
    public int Port { get; set; } = 587;
    public bool UseTls { get; set; } = true;
    public string Sender { get; set; } = "";
    public string UserName { get; set; } = "";

    // Comes from user-secrets or from the environment variable Email__Smtp__Password.
    public string Password { get; set; } = "";
}
