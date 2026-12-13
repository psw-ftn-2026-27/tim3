namespace Shared.Domain.Exceptions;

// An external service the request depends on cannot answer right now. The platform middleware
// turns it into 503, so the caller can tell a temporary outage from a server error.
public class ServiceUnavailableException : Exception
{
    public ServiceUnavailableException(string message) : base(message) { }
}
