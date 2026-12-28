namespace Shared.Infrastructure.Email;

// Never write the body to a log: it can carry a link that opens someone's account.
public sealed record EmailMessage(string Recipient, string Subject, string Body);
