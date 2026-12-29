using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Identity.Core;
using Identity.Core.DTOs;
using Identity.Core.Sessions;
using Identity.Infrastructure;
using Identity.Tests.Integration.Seeds;
using Shared.Tests.Seeds;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Identity.Tests.Integration;

public sealed class PasswordTests : BaseIntegrationTest
{
    private const string ForgotUrl = "/api/identity/forgot-password";
    private const string ResetUrl = "/api/identity/reset-password";
    private const string ChangeUrl = "/api/identity/change-password";
    private const string NewPassword = "AnotherSecret2!";

    public PasswordTests(IdentityApiFactory factory) : base(factory) { }

    [Fact]
    public async Task User_who_forgot_the_password_receives_a_reset_link()
    {
        var user = UserSeed.Explorer;
        using var client = Factory.CreateClient();

        var response = await client.PostAsJsonAsync(ForgotUrl, new ForgotPasswordDto(user.Email!));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var message = await Factory.Emails.WaitForMessageToAsync(user.Email!);
        message.Body.Should().Contain($"http://localhost:4200/reset-password?userId={user.Id}&token=");
    }

    [Fact]
    public async Task Request_for_an_unknown_address_gets_the_same_answer_and_sends_nothing()
    {
        using var client = Factory.CreateClient();
        const string unknownAddress = "nobody@test.com";
        var known = await client.PostAsJsonAsync(ForgotUrl, new ForgotPasswordDto(UserSeed.Explorer.Email!));

        var response = await client.PostAsJsonAsync(ForgotUrl, new ForgotPasswordDto(unknownAddress));

        response.StatusCode.Should().Be(known.StatusCode);
        (await response.Content.ReadAsStringAsync()).Should().Be(await known.Content.ReadAsStringAsync());
        // Messages keep their order, so once a later one arrives, an earlier one would be there too.
        await client.PostAsJsonAsync(ForgotUrl, new ForgotPasswordDto(UserSeed.SecondExplorer.Email!));
        await Factory.Emails.WaitForMessageToAsync(UserSeed.SecondExplorer.Email!);
        Factory.Emails.SentTo(unknownAddress).Should().BeEmpty();
    }

    [Fact]
    public async Task Link_from_the_sent_message_sets_the_new_password()
    {
        var user = UserSeed.Explorer;
        using var client = Factory.CreateClient();
        (await client.PostAsJsonAsync(ForgotUrl, new ForgotPasswordDto(user.Email!))).EnsureSuccessStatusCode();
        var token = AccountLinkTokens.FromMessage(await Factory.Emails.WaitForMessageToAsync(user.Email!));

        var response = await client.PostAsJsonAsync(ResetUrl, new ResetPasswordDto(user.Id, token, NewPassword));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await PasswordIsAsync(user.Id, NewPassword)).Should().BeTrue();
    }

    [Fact]
    public async Task Link_younger_than_half_an_hour_sets_the_new_password()
    {
        var user = UserSeed.Explorer;
        using var client = Factory.CreateClient();
        var token = AccountLinkTokens.ForPasswordReset(Factory, user, TimeSpan.FromMinutes(29));

        var response = await client.PostAsJsonAsync(ResetUrl, new ResetPasswordDto(user.Id, token, NewPassword));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await PasswordIsAsync(user.Id, NewPassword)).Should().BeTrue();
    }

    [Fact]
    public async Task Link_older_than_half_an_hour_keeps_the_old_password()
    {
        var user = UserSeed.Explorer;
        using var client = Factory.CreateClient();
        var token = AccountLinkTokens.ForPasswordReset(Factory, user, TimeSpan.FromMinutes(31));

        var response = await client.PostAsJsonAsync(ResetUrl, new ResetPasswordDto(user.Id, token, NewPassword));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await PasswordIsAsync(user.Id, UserSeed.Password)).Should().BeTrue();
    }

    [Fact]
    public async Task Confirmation_link_cannot_reset_a_password()
    {
        var user = UserSeed.UnconfirmedExplorer;
        using var client = Factory.CreateClient();
        var token = AccountLinkTokens.ForConfirmation(Factory, user, TimeSpan.Zero);

        var response = await client.PostAsJsonAsync(ResetUrl, new ResetPasswordDto(user.Id, token, NewPassword));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await PasswordIsAsync(user.Id, UserSeed.Password)).Should().BeTrue();
    }

    // The rule is about the second use, so the first one belongs to Arrange.
    [Fact]
    public async Task Reset_link_works_only_once()
    {
        var user = UserSeed.Explorer;
        using var client = Factory.CreateClient();
        var token = AccountLinkTokens.ForPasswordReset(Factory, user, TimeSpan.Zero);
        (await client.PostAsJsonAsync(ResetUrl, new ResetPasswordDto(user.Id, token, NewPassword))).EnsureSuccessStatusCode();

        var response = await client.PostAsJsonAsync(ResetUrl, new ResetPasswordDto(user.Id, token, "ThirdSecret3!"));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await PasswordIsAsync(user.Id, NewPassword)).Should().BeTrue();
    }

    [Fact]
    public async Task User_changes_the_password_with_the_current_one()
    {
        var user = UserSeed.Explorer;
        using var client = Factory.CreateClientFor(user.Id, "explorer");

        var response = await client.PostAsJsonAsync(ChangeUrl, new ChangePasswordDto(UserSeed.Password, NewPassword));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await PasswordIsAsync(user.Id, NewPassword)).Should().BeTrue();
    }

    [Fact]
    public async Task Wrong_current_password_keeps_the_old_one()
    {
        var user = UserSeed.Explorer;
        using var client = Factory.CreateClientFor(user.Id, "explorer");

        var response = await client.PostAsJsonAsync(ChangeUrl, new ChangePasswordDto("WrongPassword1!", NewPassword));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await PasswordIsAsync(user.Id, UserSeed.Password)).Should().BeTrue();
    }

    [Fact]
    public async Task Visitor_cannot_change_a_password()
    {
        using var client = Factory.CreateClient();

        var response = await client.PostAsJsonAsync(ChangeUrl, new ChangePasswordDto(UserSeed.Password, NewPassword));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Password_change_ends_all_sessions_of_the_user()
    {
        var user = UserSeed.Explorer;
        using var client = Factory.CreateClientFor(user.Id, "explorer");

        var response = await client.PostAsJsonAsync(ChangeUrl, new ChangePasswordDto(UserSeed.Password, NewPassword));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        await OnlySessionsOfExplorerShouldHaveEndedAsync();
    }

    [Fact]
    public async Task Password_reset_ends_all_sessions_of_the_user()
    {
        var user = UserSeed.Explorer;
        using var client = Factory.CreateClient();
        var token = AccountLinkTokens.ForPasswordReset(Factory, user, TimeSpan.Zero);

        var response = await client.PostAsJsonAsync(ResetUrl, new ResetPasswordDto(user.Id, token, NewPassword));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        await OnlySessionsOfExplorerShouldHaveEndedAsync();
    }

    [Fact]
    public async Task Rejected_password_change_leaves_the_sessions_active()
    {
        var user = UserSeed.Explorer;
        using var client = Factory.CreateClientFor(user.Id, "explorer");

        var response = await client.PostAsJsonAsync(ChangeUrl, new ChangePasswordDto("WrongPassword1!", NewPassword));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var context = Factory.CreateContext<IdentityModuleDbContext>();
        (await context.Sessions.Where(session => session.UserId == user.Id).ToListAsync())
            .Should().NotBeEmpty().And.OnlyContain(session => session.EndReason == null);
    }

    private async Task OnlySessionsOfExplorerShouldHaveEndedAsync()
    {
        using var context = Factory.CreateContext<IdentityModuleDbContext>();
        (await context.Sessions.Where(session => session.UserId == UserSeed.Explorer.Id).ToListAsync())
            .Should().NotBeEmpty().And.OnlyContain(session => session.EndReason == SessionEndReason.PasswordChanged);
        (await context.Sessions.SingleAsync(session => session.Id == SessionSeed.SecondExplorerActive.Id))
            .EndReason.Should().BeNull();
    }

    private async Task<bool> PasswordIsAsync(Guid userId, string password)
    {
        using var context = Factory.CreateContext<IdentityModuleDbContext>();
        var user = await context.Users.SingleAsync(row => row.Id == userId);
        return new PasswordHasher<ApplicationUser>().VerifyHashedPassword(user, user.PasswordHash!, password)
            != PasswordVerificationResult.Failed;
    }
}
