namespace Shared.Infrastructure.ExternalServices;

// Thrown before the network by ApiKeyHandler and turned into an outcome by ExternalServiceCall;
// it never leaves the shared support.
internal sealed class ExternalServiceNotConfiguredException : Exception
{
    public ExternalServiceNotConfiguredException() : base("The external service has no API key.") { }
}
