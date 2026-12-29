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

    private static string Credential(RsaSecurityKey key, string application, DateTime expires)
    {
        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = "https://accounts.google.com",
            Audience = application,
            IssuedAt = expires.AddHours(-1),
            NotBefore = expires.AddHours(-1),
            Expires = expires,
            Claims = new Dictionary<string, object>
            {
                ["sub"] = "google-id",
                ["email"] = "traveler@gmail.com",
                ["email_verified"] = true
            },
            SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.RsaSha256)
        });
    }

    // Registered through the shared AddExternalService, exactly as the module does, but with a
    // handler that answers with our public key in place of the network.
    private static IGoogleCredentialVerifier Verifier()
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
        services.Configure<GoogleSignInSettings>(settings => settings.ClientId = OurApplication);
        services.AddExternalService<IGoogleCredentialVerifier, GoogleCredentialVerifier>(
                configuration, GoogleCredentialVerifier.ServiceName)
            .ConfigurePrimaryHttpMessageHandler(() => new FakeHttpHandler(GooglePublicKeys()));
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
