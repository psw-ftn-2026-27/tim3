using System.Security.Cryptography;
using System.Text.Json;
using FluentAssertions;
using Identity.Core;
using Identity.Core.GoogleSignIn;
using Identity.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Shared.Domain.Exceptions;
using Shared.Infrastructure.ExternalServices;
using Xunit;

namespace Identity.Tests.Unit;

public sealed class GoogleCredentialVerifierTests
{
    private const string OurApplication = "our-application";

    // Both keys have the same ID, so a wrong signature is rejected because of the signature itself.
    private static readonly RsaSecurityKey GoogleKey = new(RSA.Create(2048)) { KeyId = "key-1" };
    private static readonly RsaSecurityKey ForeignKey = new(RSA.Create(2048)) { KeyId = "key-1" };

    [Fact]
    public async Task Credential_that_Google_issued_to_our_application_tells_who_the_user_is()
    {
        var credential = Credential(GoogleKey, OurApplication, DateTime.UtcNow.AddHours(1));

        var result = await Verifier().VerifyAsync(credential);

        result.Value.Should().Be(new GoogleIdentity("google-id", "traveler@gmail.com", true));
    }

    [Fact]
    public async Task Credential_with_a_wrong_signature_is_rejected()
    {
        var credential = Credential(ForeignKey, OurApplication, DateTime.UtcNow.AddHours(1));

        var result = await Verifier().VerifyAsync(credential);

        result.Outcome.Should().Be(ExternalServiceOutcome.NoResult);
    }

    [Fact]
    public async Task Expired_credential_is_rejected()
    {
        var credential = Credential(GoogleKey, OurApplication, DateTime.UtcNow.AddHours(-1));

        var result = await Verifier().VerifyAsync(credential);

        result.Outcome.Should().Be(ExternalServiceOutcome.NoResult);
    }

    [Fact]
    public async Task Credential_issued_to_another_application_is_rejected()
    {
        var credential = Credential(GoogleKey, "another-application", DateTime.UtcNow.AddHours(1));

        var result = await Verifier().VerifyAsync(credential);

        result.Outcome.Should().Be(ExternalServiceOutcome.NoResult);
    }

    [Fact]
    public async Task Credential_from_another_issuer_is_rejected()
    {
        var token = ValidToken();
        token.Issuer = "https://accounts.example.com";

        var result = await Verifier().VerifyAsync(Write(token));

        result.Outcome.Should().Be(ExternalServiceOutcome.NoResult);
    }

    // Signed with Google's own key, so only the list of allowed algorithms can reject it.
    [Fact]
    public async Task Credential_signed_with_another_algorithm_is_rejected()
    {
        var token = ValidToken();
        token.SigningCredentials = new SigningCredentials(GoogleKey, SecurityAlgorithms.RsaSha512);

        var result = await Verifier().VerifyAsync(Write(token));

        result.Outcome.Should().Be(ExternalServiceOutcome.NoResult);
    }

    // Google's public key is known to everyone, so it must not work as the secret of a symmetric signature.
    [Fact]
    public async Task Credential_signed_symmetrically_with_the_public_key_is_rejected()
    {
        var token = ValidToken();
        var publicKey = new SymmetricSecurityKey(GoogleKey.Rsa.ExportSubjectPublicKeyInfo()) { KeyId = GoogleKey.KeyId };
        token.SigningCredentials = new SigningCredentials(publicKey, SecurityAlgorithms.HmacSha256);

        var result = await Verifier().VerifyAsync(Write(token));

        result.Outcome.Should().Be(ExternalServiceOutcome.NoResult);
    }

    // Without signing credentials the token's algorithm is "none".
    [Fact]
    public async Task Unsigned_credential_is_rejected()
    {
        var token = ValidToken();
        token.SigningCredentials = null;

        var result = await Verifier().VerifyAsync(Write(token));

        result.Outcome.Should().Be(ExternalServiceOutcome.NoResult);
    }

    [Theory]
    [InlineData("sub")]
    [InlineData("email")]
    public async Task Credential_that_does_not_say_who_the_user_is_is_rejected(string missingClaim)
    {
        var token = ValidToken();
        token.Claims.Remove(missingClaim);

        var result = await Verifier().VerifyAsync(Write(token));

        result.Outcome.Should().Be(ExternalServiceOutcome.NoResult);
    }

    [Fact]
    public async Task Credential_that_does_not_say_whether_the_address_is_confirmed_counts_as_unconfirmed()
    {
        var token = ValidToken();
        token.Claims.Remove("email_verified");

        var verify = () => Verifier().VerifyAsync(Write(token));

        await verify.Should().ThrowAsync<DomainException>();
    }

    [Fact]
    public async Task Credential_cannot_be_checked_while_Google_publishes_no_keys()
    {
        var result = await Verifier(publicKeys: """{ "keys": [] }""").VerifyAsync(Write(ValidToken()));

        result.Outcome.Should().Be(ExternalServiceOutcome.Unavailable);
    }

    [Fact]
    public async Task Credential_cannot_be_checked_without_the_ID_of_our_application()
    {
        var result = await Verifier(clientId: "").VerifyAsync(Write(ValidToken()));

        result.Outcome.Should().Be(ExternalServiceOutcome.Unavailable);
    }

    private static string Credential(RsaSecurityKey key, string application, DateTime expires)
    {
        var token = ValidToken();
        token.Audience = application;
        token.IssuedAt = expires.AddHours(-1);
        token.NotBefore = expires.AddHours(-1);
        token.Expires = expires;
        token.SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.RsaSha256);
        return Write(token);
    }

    // Each test changes only what should make the credential invalid.
    private static SecurityTokenDescriptor ValidToken()
    {
        return new SecurityTokenDescriptor
        {
            Issuer = "https://accounts.google.com",
            Audience = OurApplication,
            Expires = DateTime.UtcNow.AddHours(1),
            Claims = new Dictionary<string, object>
            {
                ["sub"] = "google-id",
                ["email"] = "traveler@gmail.com",
                ["email_verified"] = true
            },
            SigningCredentials = new SigningCredentials(GoogleKey, SecurityAlgorithms.RsaSha256)
        };
    }

    private static string Write(SecurityTokenDescriptor token)
    {
        return new JsonWebTokenHandler().CreateToken(token);
    }

    // Registered through the shared AddExternalService, exactly as the module does, but with a
    // handler that answers with our public key in place of the network.
    private static IGoogleCredentialVerifier Verifier(string clientId = OurApplication, string? publicKeys = null)
    {
        const string prefix = $"ExternalServices:{GoogleCredentialVerifier.ServiceName}";
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            [$"{prefix}:BaseUrl"] = "https://service.test/",
            [$"{prefix}:UserAgent"] = "Explorer/1.0",
            [$"{prefix}:Authentication"] = "None",
            [$"{prefix}:Timeouts:Attempt"] = "00:00:10",
            [$"{prefix}:Timeouts:Total"] = "00:00:30",
            [$"{prefix}:Limits:RequestsPerSecond"] = "100",
            [$"{prefix}:Limits:QueueLimit"] = "10",
            [$"{prefix}:Retry:Count"] = "0",
            [$"{prefix}:Retry:BaseDelay"] = "00:00:00",
            [$"{prefix}:CircuitBreaker:Failures"] = "5",
            [$"{prefix}:CircuitBreaker:SamplingDuration"] = "00:00:30",
            [$"{prefix}:CircuitBreaker:BreakDuration"] = "00:00:30"
        }).Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.Configure<GoogleSignInSettings>(settings => settings.ClientId = clientId);
        services.AddExternalService<IGoogleCredentialVerifier, GoogleCredentialVerifier>(
                configuration, GoogleCredentialVerifier.ServiceName)
            .ConfigurePrimaryHttpMessageHandler(() => new FakeHttpHandler(publicKeys ?? GooglePublicKeys()));
        return services.BuildServiceProvider().GetRequiredService<IGoogleCredentialVerifier>();
    }

    private static string GooglePublicKeys()
    {
        var parameters = GoogleKey.Rsa.ExportParameters(false);
        var key = new
        {
            kty = "RSA",
            use = "sig",
            alg = "RS256",
            kid = GoogleKey.KeyId,
            n = Base64UrlEncoder.Encode(parameters.Modulus),
            e = Base64UrlEncoder.Encode(parameters.Exponent)
        };
        return JsonSerializer.Serialize(new { keys = new[] { key } });
    }
}
