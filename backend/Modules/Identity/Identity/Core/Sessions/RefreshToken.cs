using Shared.Domain;

namespace Identity.Core.Sessions;

public sealed class RefreshToken : Entity
{
    public const int LifetimeInDays = 7;

    // P4: two tabs can send the same token at nearly the same moment.
    public static readonly TimeSpan ReuseTolerance = TimeSpan.FromSeconds(10);

    public string Hash { get; private set; } = "";
    public DateTime ExpiresAt { get; private set; }
    public DateTime? ReplacedAt { get; private set; }

    private RefreshToken() { }

    internal RefreshToken(string hash, DateTime issuedAt) : base(Guid.NewGuid())
    {
        Hash = hash;
        ExpiresAt = issuedAt.AddDays(LifetimeInDays);
    }

    // Only an unused token expires. A used one is judged by the time of its replacement.
    internal bool IsExpiredAt(DateTime moment)
    {
        return ReplacedAt is null && moment > ExpiresAt;
    }

    internal bool IsReusedTooLateAt(DateTime moment)
    {
        return moment - ReplacedAt > ReuseTolerance;
    }

    // The first replacement counts, so repeated use cannot prolong the tolerance.
    internal void Replace(DateTime moment)
    {
        ReplacedAt ??= moment;
    }
}
