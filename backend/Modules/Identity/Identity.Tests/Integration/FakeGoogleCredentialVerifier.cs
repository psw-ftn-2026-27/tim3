using Identity.Core;
using Identity.Core.GoogleSignIn;
using Identity.Tests.Integration.Seeds;
using Shared.Infrastructure.ExternalServices;
using Shared.Tests.Seeds;

namespace Identity.Tests.Integration;

// Knows a few prepared credentials instead of asking Google for its keys; any other one is invalid.
public sealed class FakeGoogleCredentialVerifier : IGoogleCredentialVerifier
{
    public const string NewUser = "new-user";
    public const string ConfirmedUser = "confirmed-user";
    public const string UnconfirmedUser = "unconfirmed-user";
    public const string LinkedUserWithNewAddress = "linked-user-with-new-address";
    public const string NewUserWithTakenDisplayName = "new-user-with-taken-display-name";

    public static readonly IReadOnlyDictionary<string, GoogleIdentity> Identities = new Dictionary<string, GoogleIdentity>
    {
        [NewUser] = new("google-new-user", "new.traveler@gmail.com", true),
        [ConfirmedUser] = new("google-confirmed-user", UserSeed.Explorer.Email!, true),
        [UnconfirmedUser] = new("google-unconfirmed-user", UserSeed.UnconfirmedExplorer.Email!, true),
        [LinkedUserWithNewAddress] = new(GoogleLoginSeed.SecondExplorerLinked.ProviderKey, "changed.address@gmail.com", true),
        [NewUserWithTakenDisplayName] = new("google-taken-display-name", "explorer@gmail.com", true)
    };

    public Task<ExternalServiceResult<GoogleIdentity>> VerifyAsync(string credential)
    {
        return Task.FromResult(Identities.TryGetValue(credential, out var identity)
            ? ExternalServiceResult<GoogleIdentity>.Success(identity)
            : ExternalServiceResult<GoogleIdentity>.NoResult());
    }
}
