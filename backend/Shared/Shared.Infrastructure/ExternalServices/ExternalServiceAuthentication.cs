namespace Shared.Infrastructure.ExternalServices;

// Where the API key travels: nowhere (the service needs no key), in a request header, or in a
// query parameter. KeyName in the configuration names the header or the parameter.
public enum ExternalServiceAuthentication
{
    None,
    Header,
    Query
}
