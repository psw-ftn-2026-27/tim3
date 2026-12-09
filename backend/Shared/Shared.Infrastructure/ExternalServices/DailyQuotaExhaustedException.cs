namespace Shared.Infrastructure.ExternalServices;

// Thrown before the network by DailyQuotaHandler and turned into an outcome by ExternalServiceCall;
// it never leaves the shared support.
internal sealed class DailyQuotaExhaustedException : Exception
{
    public DailyQuotaExhaustedException() : base("The external service's daily quota is spent.") { }
}
