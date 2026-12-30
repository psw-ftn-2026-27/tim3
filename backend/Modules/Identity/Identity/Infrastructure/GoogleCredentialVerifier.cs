using System.Net.Http.Json;
using System.Text.Json;
using Identity.Core;
using Identity.Core.GoogleSignIn;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Shared.Infrastructure.ExternalServices;

namespace Identity.Infrastructure;

// Checks the credential here, with Google's public keys; the credential itself is not sent anywhere.
internal sealed class GoogleCredentialVerifier : IGoogleCredentialVerifier
{
    public const string ServiceName = "GoogleKeys";

    private static readonly string[] Issuers = ["https://accounts.google.com", "accounts.google.com"];

    private readonly HttpClient _http;
    private readonly GoogleSignInSettings _settings;

    public GoogleCredentialVerifier(HttpClient http, IOptions<GoogleSignInSettings> settings)
    {
        _http = http;
        _settings = settings.Value;
    }

    public async Task<ExternalServiceResult<GoogleIdentity>> VerifyAsync(string credential)
    {
        if (string.IsNullOrWhiteSpace(_settings.ClientId))
        {
            return ExternalServiceResult<GoogleIdentity>.Unavailable(ExternalServiceUnavailableReason.NotConfigured);
        }

        return await ExternalServiceCall.GetAsync(_http, "certs", response => ReadAsync(response, credential));
    }

    private async Task<ExternalServiceResult<GoogleIdentity>> ReadAsync(HttpResponseMessage response, string credential)
    {
        response.EnsureSuccessStatusCode();

        // Read as JSON first, so an answer that is not JSON ends as an unavailable service.
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var keys = new JsonWebKeySet(body.GetRawText()).GetSigningKeys();
        return keys.Count == 0
            ? ExternalServiceResult<GoogleIdentity>.Unavailable(ExternalServiceUnavailableReason.Unavailable)
            : await ValidateAsync(credential, keys);
    }

    private async Task<ExternalServiceResult<GoogleIdentity>> ValidateAsync(string credential, IList<SecurityKey> keys)
    {
        // Lifetime and signature are checked by default. The default clock skew of 5 minutes stays,
        // because Google's clock and ours may differ.
        var validation = await new JsonWebTokenHandler().ValidateTokenAsync(credential, new TokenValidationParameters
        {
            ValidIssuers = Issuers,
            ValidAudience = _settings.ClientId,
            IssuerSigningKeys = keys,
            ValidAlgorithms = [SecurityAlgorithms.RsaSha256]
        });
        return validation.IsValid
            ? IdentityFrom((JsonWebToken)validation.SecurityToken)
            : ExternalServiceResult<GoogleIdentity>.NoResult();
    }

    private static ExternalServiceResult<GoogleIdentity> IdentityFrom(JsonWebToken token)
    {
        if (!token.TryGetPayloadValue<string>("sub", out var googleId)
            || !token.TryGetPayloadValue<string>("email", out var email))
        {
            return ExternalServiceResult<GoogleIdentity>.NoResult();
        }

        var emailConfirmed = token.TryGetPayloadValue<bool>("email_verified", out var verified) && verified;
        return ExternalServiceResult<GoogleIdentity>.Success(new GoogleIdentity(googleId, email, emailConfirmed));
    }
}
