using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using FluentAssertions;
using Identity.Core.DTOs;
using Identity.Core.Sessions;
using Identity.Infrastructure;
using Identity.Tests.Integration.Seeds;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Net.Http.Headers;
using Shared.Tests;
using Shared.Tests.Seeds;
using Xunit;

namespace Identity.Tests.Integration.SessionManagement;

public sealed class SessionManagementCommandTests : BaseIntegrationTest
{
    private const string RefreshUrl = "/api/identity/refresh";
    private const string LogoutUrl = "/api/identity/logout";
    private const string CookieName = "explorer.refresh";

    public SessionManagementCommandTests(IdentityApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Login_starts_a_new_session()
    {
        using var client = Factory.CreateClient();
        var request = new LoginDto(UserSeed.Explorer.Email!, UserSeed.Password);

        var response = await client.PostAsJsonAsync("/api/identity/login", request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var cookie = RefreshCookie(response);
        cookie.HttpOnly.Should().BeTrue();
        cookie.SameSite.Should().Be(SameSiteMode.Strict);
        cookie.Path.Value.Should().Be("/api/identity");
        cookie.Expires.Should().BeCloseTo(DateTimeOffset.UtcNow.AddDays(7), TimeSpan.FromMinutes(1));
        var session = await SessionWithTokenAsync(cookie.Value.Value!);
        SessionSeed.All.Should().NotContain(seeded => seeded.Id == session.Id);
        session.UserId.Should().Be(WellKnownUsers.Explorer);
        session.EndReason.Should().BeNull();
    }

    [Fact]
    public async Task Banned_user_with_the_right_password_learns_the_reason_and_the_end_of_the_ban_but_gets_no_session()
    {
        using var client = Factory.CreateClient();
        var ban = BanHistorySeed.UnconfirmedExplorerBannedAgainAfterLift.ActiveBanAt(DateTime.UtcNow)!;
        var request = new LoginDto(UserSeed.UnconfirmedExplorer.Email!, UserSeed.Password);

        var response = await client.PostAsJsonAsync("/api/identity/login", request);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        problem.GetProperty("reason").GetString().Should().Be("Banned");
        problem.GetProperty("banReason").GetString().Should().Be(ban.Reason);
        problem.GetProperty("bannedUntil").GetDateTime().Should().BeCloseTo(ban.BannedUntil!.Value, TimeSpan.FromSeconds(1));
        response.Headers.Contains(HeaderNames.SetCookie).Should().BeFalse();
        using var context = Factory.CreateContext<IdentityModuleDbContext>();
        (await context.Sessions.AnyAsync(session => session.UserId == UserSeed.UnconfirmedExplorer.Id)).Should().BeFalse();
    }

    [Fact]
    public async Task Banned_user_with_a_wrong_password_does_not_learn_about_the_ban()
    {
        using var client = Factory.CreateClient();
        var request = new LoginDto(UserSeed.UnconfirmedExplorer.Email!, "WrongPassword1!");

        var response = await client.PostAsJsonAsync("/api/identity/login", request);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        problem!.Title.Should().Be("Invalid email or password.");
        problem.Extensions.Should().NotContainKeys("reason", "banReason", "bannedUntil");
    }

    // The lift goes through its own endpoint, so the login meets exactly what a lift leaves behind.
    [Fact]
    public async Task User_whose_ban_was_lifted_logs_in_but_the_sessions_ended_by_the_ban_stay_ended()
    {
        using var administrator = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var lift = await administrator.PostAsync($"/api/identity/accounts/{WellKnownUsers.ThirdExplorer}/lift-ban", null);
        lift.EnsureSuccessStatusCode();
        using var client = Factory.CreateClient();
        var request = new LoginDto(UserSeed.ThirdExplorer.Email!, UserSeed.Password);

        var response = await client.PostAsJsonAsync("/api/identity/login", request);

        await ShouldStartNewSessionAsync(response, WellKnownUsers.ThirdExplorer);
        (await EndReasonAsync(SessionSeed.ThirdExplorerEndedByBan)).Should().Be(SessionEndReason.Banned);
    }

    [Fact]
    public async Task User_whose_ban_has_expired_logs_in()
    {
        using var client = Factory.CreateClient();
        var request = new LoginDto(UserSeed.FourthExplorer.Email!, UserSeed.Password);

        var response = await client.PostAsJsonAsync("/api/identity/login", request);

        await ShouldStartNewSessionAsync(response, WellKnownUsers.FourthExplorer);
    }

    [Fact]
    public async Task User_refreshes_the_session_and_gets_a_new_JWT()
    {
        using var client = ClientWithToken(SessionSeed.LaptopToken);

        var response = await client.PostAsync(RefreshUrl, null);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<AccessTokenDto>();
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(body!.AccessToken);
        jwt.Subject.Should().Be(WellKnownUsers.Explorer.ToString());
        jwt.Claims.Should().Contain(claim => claim.Type == ClaimTypes.Role && claim.Value == "explorer");
        jwt.ValidTo.Should().BeCloseTo(DateTime.UtcNow.AddMinutes(15), TimeSpan.FromMinutes(1));
        var session = await SessionWithTokenAsync(RefreshCookie(response).Value.Value!);
        session.Id.Should().Be(SessionSeed.ExplorerOnLaptopRefreshedAnHourAgo.Id);
        session.Tokens.Single(token => token.Hash == RefreshTokenSecret.Hash(SessionSeed.LaptopToken))
            .ReplacedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task Used_token_that_arrives_late_is_rejected_and_ends_only_its_own_session()
    {
        using var client = ClientWithToken(SessionSeed.LaptopUsedToken);

        var response = await client.PostAsync(RefreshUrl, null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await ReasonAsync(response)).Should().Be("TokenReused");
        (await EndReasonAsync(SessionSeed.ExplorerOnLaptopRefreshedAnHourAgo)).Should().Be(SessionEndReason.TokenReused);
        (await EndReasonAsync(SessionSeed.ExplorerOnPhone)).Should().BeNull();
    }

    [Theory]
    [InlineData(SessionSeed.ExpiredToken, "Expired")]
    [InlineData(SessionSeed.PasswordChangedToken, "PasswordChanged")]
    [InlineData("token-that-no-session-has", "SessionNotFound")]
    public async Task Rejected_refresh_tells_the_reason_and_gives_no_new_token(string token, string reason)
    {
        using var client = ClientWithToken(token);
        var tokensBefore = await CountTokensAsync();

        var response = await client.PostAsync(RefreshUrl, null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await ReasonAsync(response)).Should().Be(reason);
        response.Headers.Contains(HeaderNames.SetCookie).Should().BeFalse();
        (await CountTokensAsync()).Should().Be(tokensBefore);
    }

    [Fact]
    public async Task Banned_user_cannot_refresh_a_session_that_the_ban_did_not_end()
    {
        using var client = ClientWithToken(SessionSeed.StartedDuringBanToken);

        var response = await client.PostAsync(RefreshUrl, null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await ReasonAsync(response)).Should().Be("Banned");
        (await EndReasonAsync(SessionSeed.ThirdExplorerStartedDuringBan)).Should().Be(SessionEndReason.Banned);
    }

    [Fact]
    public async Task User_whose_ban_has_expired_refreshes_the_session()
    {
        using var client = ClientWithToken(SessionSeed.StartedAfterExpiredBanToken);

        var response = await client.PostAsync(RefreshUrl, null);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var session = await SessionWithTokenAsync(RefreshCookie(response).Value.Value!);
        session.Id.Should().Be(SessionSeed.FourthExplorerStartedAfterExpiredBan.Id);
        session.EndReason.Should().BeNull();
    }

    [Fact]
    public async Task Visitor_without_a_token_cannot_refresh_a_session()
    {
        using var client = Factory.CreateClient();

        var response = await client.PostAsync(RefreshUrl, null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await ReasonAsync(response)).Should().Be("SessionNotFound");
    }

    [Fact]
    public async Task Logout_ends_only_the_current_session()
    {
        using var client = ClientWithToken(SessionSeed.LaptopToken);

        var response = await client.PostAsync(LogoutUrl, null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        RefreshCookie(response).Expires.Should().BeBefore(DateTimeOffset.UtcNow);
        (await EndReasonAsync(SessionSeed.ExplorerOnLaptopRefreshedAnHourAgo)).Should().Be(SessionEndReason.LoggedOut);
        (await EndReasonAsync(SessionSeed.ExplorerOnPhone)).Should().BeNull();
    }

    [Fact]
    public async Task Logout_with_an_unknown_token_ends_no_session()
    {
        using var client = ClientWithToken("token-that-no-session-has");
        var activeBefore = await CountActiveAsync();

        var response = await client.PostAsync(LogoutUrl, null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await CountActiveAsync()).Should().Be(activeBefore);
    }

    private HttpClient ClientWithToken(string refreshToken)
    {
        var client = Factory.CreateClient();
        client.DefaultRequestHeaders.Add(HeaderNames.Cookie, $"{CookieName}={refreshToken}");
        return client;
    }

    private async Task ShouldStartNewSessionAsync(HttpResponseMessage response, Guid userId)
    {
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<AccessTokenDto>();
        new JwtSecurityTokenHandler().ReadJwtToken(body!.AccessToken).Subject.Should().Be(userId.ToString());
        var session = await SessionWithTokenAsync(RefreshCookie(response).Value.Value!);
        SessionSeed.All.Should().NotContain(seeded => seeded.Id == session.Id);
        session.UserId.Should().Be(userId);
        session.EndReason.Should().BeNull();
    }

    private static SetCookieHeaderValue RefreshCookie(HttpResponseMessage response)
    {
        var cookies = SetCookieHeaderValue.ParseList(response.Headers.GetValues(HeaderNames.SetCookie).ToList());
        return cookies.Single(cookie => cookie.Name == CookieName);
    }

    private static async Task<string?> ReasonAsync(HttpResponseMessage response)
    {
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        return problem!.Extensions["reason"]?.ToString();
    }

    private async Task<Session> SessionWithTokenAsync(string refreshToken)
    {
        using var context = Factory.CreateContext<IdentityModuleDbContext>();
        var hash = RefreshTokenSecret.Hash(refreshToken);
        return await context.Sessions.Include(session => session.Tokens)
            .SingleAsync(session => session.Tokens.Any(token => token.Hash == hash));
    }

    private async Task<SessionEndReason?> EndReasonAsync(Session seeded)
    {
        using var context = Factory.CreateContext<IdentityModuleDbContext>();
        return (await context.Sessions.SingleAsync(session => session.Id == seeded.Id)).EndReason;
    }

    private async Task<int> CountTokensAsync()
    {
        using var context = Factory.CreateContext<IdentityModuleDbContext>();
        return await context.Sessions.SelectMany(session => session.Tokens).CountAsync();
    }

    private async Task<int> CountActiveAsync()
    {
        using var context = Factory.CreateContext<IdentityModuleDbContext>();
        return await context.Sessions.CountAsync(session => session.EndReason == null);
    }
}
