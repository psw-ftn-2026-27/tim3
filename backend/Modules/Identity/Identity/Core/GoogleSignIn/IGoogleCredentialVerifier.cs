using Shared.Infrastructure.ExternalServices;

namespace Identity.Core.GoogleSignIn;

public interface IGoogleCredentialVerifier
{
    // No result means that the credential is not valid: wrongly signed, expired, or not issued to us.
    Task<ExternalServiceResult<GoogleIdentity>> VerifyAsync(string credential);
}
