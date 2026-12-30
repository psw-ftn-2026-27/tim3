using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Identity.Core.DTOs;
using Identity.Core.GoogleSignIn;
using Identity.Core.Sessions;
using Identity.Infrastructure;
using Identity.Tests.Integration.Seeds;
using Microsoft.EntityFrameworkCore;
using Microsoft.Net.Http.Headers;
using Shared.Tests;
using Shared.Tests.Seeds;
using Xunit;

namespace Identity.Tests.Integration.GoogleSignIn;

public sealed class GoogleSignInCommandTests : BaseIntegrationTest
{
    private const string Url = "/api/identity/google-sign-in";

    public GoogleSignInCommandTests(IdentityApiFactory factory) : base(factory) { }

    [Fact]
    public async Task New_user_gets_a_confirmed_explorer_account_linked_to_Google()
    {
        using var client = Factory.CreateClient();
        var identity = FakeGoogleCredentialVerifier.Identities[FakeGoogleCredentialVerifier.NewUser];

        var response = await client.PostAsJsonAsync(Url, new GoogleSignInDto(FakeGoogleCredentialVerifier.NewUser));

        using var context = Factory.CreateContext<IdentityModuleDbContext>();
        var user = await context.Users.SingleAsync(row => row.Email == identity.Email);
        user.EmailConfirmed.Should().BeTrue();
        (await context.UserRoles.SingleAsync(role => role.UserId == user.Id)).RoleId.Should().Be(RoleSeed.Explorer.Id);
        (await LinkedUserAsync(identity.GoogleId)).Should().Be(user.Id);
        await ShouldStartSessionAsync(response, user.Id);
    }

    [Fact]
    public async Task Existing_user_with_a_confirmed_address_is_linked_to_Google_and_gets_no_second_account()
    {
        using var client = Factory.CreateClient();
        var identity = FakeGoogleCredentialVerifier.Identities[FakeGoogleCredentialVerifier.ConfirmedUser];
        var usersBefore = await CountUsersAsync();

        var response = await client.PostAsJsonAsync(Url, new GoogleSignInDto(FakeGoogleCredentialVerifier.ConfirmedUser));

        await ShouldStartSessionAsync(response, WellKnownUsers.Explorer);
        (await LinkedUserAsync(identity.GoogleId)).Should().Be(WellKnownUsers.Explorer);
        (await CountUsersAsync()).Should().Be(usersBefore);
    }

    [Fact]
    public async Task Linked_user_enters_the_same_account_after_changing_the_address_at_Google()
    {
        using var client = Factory.CreateClient();
        var usersBefore = await CountUsersAsync();

        var response = await client.PostAsJsonAsync(
            Url, new GoogleSignInDto(FakeGoogleCredentialVerifier.LinkedUserWithNewAddress));

        await ShouldStartSessionAsync(response, WellKnownUsers.SecondExplorer);
        (await CountUsersAsync()).Should().Be(usersBefore);
    }

    [Fact]
    public async Task Existing_user_with_an_unconfirmed_address_is_neither_linked_nor_signed_in()
    {
        using var client = Factory.CreateClient();
        var identity = FakeGoogleCredentialVerifier.Identities[FakeGoogleCredentialVerifier.UnconfirmedUser];

        var response = await client.PostAsJsonAsync(Url, new GoogleSignInDto(FakeGoogleCredentialVerifier.UnconfirmedUser));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        problem.GetProperty("reason").GetString().Should().Be("EmailNotConfirmed");
        response.Headers.Contains(HeaderNames.SetCookie).Should().BeFalse();
        (await LinkedUserAsync(identity.GoogleId)).Should().BeNull();
        using var context = Factory.CreateContext<IdentityModuleDbContext>();
        (await context.Sessions.AnyAsync(session => session.UserId == WellKnownUsers.UnconfirmedExplorer)).Should().BeFalse();
    }

    [Fact]
    public async Task New_user_whose_display_name_is_taken_gets_no_account()
    {
        using var client = Factory.CreateClient();
        var identity = FakeGoogleCredentialVerifier.Identities[FakeGoogleCredentialVerifier.NewUserWithTakenDisplayName];

        var response = await client.PostAsJsonAsync(
            Url, new GoogleSignInDto(FakeGoogleCredentialVerifier.NewUserWithTakenDisplayName));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var context = Factory.CreateContext<IdentityModuleDbContext>();
        (await context.Users.AnyAsync(user => user.Email == identity.Email)).Should().BeFalse();
        (await LinkedUserAsync(identity.GoogleId)).Should().BeNull();
    }

    [Fact]
    public async Task Banned_user_learns_the_reason_and_the_end_of_the_ban_but_gets_no_session()
    {
        using var client = Factory.CreateClient();
        var ban = BanHistorySeed.ThirdExplorerBannedPermanently.ActiveBanAt(DateTime.UtcNow)!;
        var sessionsBefore = await CountSessionsAsync();

        var response = await client.PostAsJsonAsync(Url, new GoogleSignInDto(FakeGoogleCredentialVerifier.BannedUser));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        problem.GetProperty("reason").GetString().Should().Be("Banned");
        problem.GetProperty("banReason").GetString().Should().Be(ban.Reason);
        problem.GetProperty("bannedUntil").ValueKind.Should().Be(JsonValueKind.Null);
        response.Headers.Contains(HeaderNames.SetCookie).Should().BeFalse();
        (await CountSessionsAsync()).Should().Be(sessionsBefore);
    }

    [Theory]
    [InlineData("invalid-credential", HttpStatusCode.Unauthorized)]
    [InlineData(FakeGoogleCredentialVerifier.WhileGoogleIsUnavailable, HttpStatusCode.ServiceUnavailable)]
    public async Task Credential_that_is_invalid_or_cannot_be_checked_makes_no_account_and_no_session(
        string credential, HttpStatusCode expected)
    {
        using var client = Factory.CreateClient();
        var usersBefore = await CountUsersAsync();
        var sessionsBefore = await CountSessionsAsync();

        var response = await client.PostAsJsonAsync(Url, new GoogleSignInDto(credential));

        response.StatusCode.Should().Be(expected);
        response.Headers.Contains(HeaderNames.SetCookie).Should().BeFalse();
        (await CountUsersAsync()).Should().Be(usersBefore);
        (await CountSessionsAsync()).Should().Be(sessionsBefore);
    }

    // The session is found by the token in the cookie, so it is the one this sign-in started.
    private async Task ShouldStartSessionAsync(HttpResponseMessage response, Guid userId)
    {
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<AccessTokenDto>();
        new JwtSecurityTokenHandler().ReadJwtToken(body!.AccessToken).Subject.Should().Be(userId.ToString());
        var cookies = SetCookieHeaderValue.ParseList(response.Headers.GetValues(HeaderNames.SetCookie).ToList());
        var hash = RefreshTokenSecret.Hash(cookies.Single(cookie => cookie.Name == "explorer.refresh").Value.Value!);
        using var context = Factory.CreateContext<IdentityModuleDbContext>();
        var session = await context.Sessions.SingleAsync(row => row.Tokens.Any(token => token.Hash == hash));
        session.UserId.Should().Be(userId);
    }

    private async Task<Guid?> LinkedUserAsync(string googleId)
    {
        using var context = Factory.CreateContext<IdentityModuleDbContext>();
        var login = await context.UserLogins.SingleOrDefaultAsync(
            row => row.LoginProvider == "Google" && row.ProviderKey == googleId);
        return login?.UserId;
    }

    private async Task<int> CountUsersAsync()
    {
        using var context = Factory.CreateContext<IdentityModuleDbContext>();
        return await context.Users.CountAsync();
    }

    private async Task<int> CountSessionsAsync()
    {
        using var context = Factory.CreateContext<IdentityModuleDbContext>();
        return await context.Sessions.CountAsync();
    }
}
