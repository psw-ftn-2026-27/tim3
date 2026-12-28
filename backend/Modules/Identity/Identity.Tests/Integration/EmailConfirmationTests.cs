using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Identity.Core.DTOs;
using Identity.Infrastructure;
using Identity.Tests.Integration.Seeds;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Identity.Tests.Integration;

public sealed class EmailConfirmationTests : BaseIntegrationTest
{
    private const string ConfirmUrl = "/api/identity/confirm-email";
    private const string ResendUrl = "/api/identity/resend-confirmation";

    public EmailConfirmationTests(IdentityApiFactory factory) : base(factory) { }

    [Fact]
    public async Task New_user_is_not_confirmed_and_receives_a_confirmation_link()
    {
        using var client = Factory.CreateClient();
        var request = new RegisterDto("waiting-for-link@test.com", "BrandNewSecret1!");

        var response = await client.PostAsJsonAsync("/api/identity/register", request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var context = Factory.CreateContext<IdentityModuleDbContext>();
        var user = await context.Users.SingleAsync(row => row.Email == request.Email);
        user.EmailConfirmed.Should().BeFalse();
        var message = await Factory.Emails.WaitForMessageToAsync(request.Email);
        message.Body.Should().Contain($"http://localhost:4200/confirm-email?userId={user.Id}&token=");
    }

    [Fact]
    public async Task Link_from_the_sent_message_confirms_the_address()
    {
        var user = UserSeed.UnconfirmedExplorer;
        using var client = Factory.CreateClientFor(user.Id, "explorer");
        (await client.PostAsync(ResendUrl, null)).EnsureSuccessStatusCode();
        var token = AccountLinkTokens.FromMessage(await Factory.Emails.WaitForMessageToAsync(user.Email!));

        var response = await client.PostAsJsonAsync(ConfirmUrl, new ConfirmEmailDto(user.Id, token));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await IsConfirmedAsync(user.Id)).Should().BeTrue();
    }

    [Fact]
    public async Task Link_younger_than_a_day_confirms_the_address()
    {
        var user = UserSeed.UnconfirmedExplorer;
        using var client = Factory.CreateClient();
        var token = AccountLinkTokens.ForConfirmation(Factory, user, TimeSpan.FromHours(23.9));

        var response = await client.PostAsJsonAsync(ConfirmUrl, new ConfirmEmailDto(user.Id, token));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await IsConfirmedAsync(user.Id)).Should().BeTrue();
    }

    [Fact]
    public async Task Link_older_than_a_day_does_not_confirm_the_address()
    {
        var user = UserSeed.UnconfirmedExplorer;
        using var client = Factory.CreateClient();
        var token = AccountLinkTokens.ForConfirmation(Factory, user, TimeSpan.FromHours(24.1));

        var response = await client.PostAsJsonAsync(ConfirmUrl, new ConfirmEmailDto(user.Id, token));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await IsConfirmedAsync(user.Id)).Should().BeFalse();
    }

    [Fact]
    public async Task Link_of_another_user_does_not_confirm_the_address()
    {
        var user = UserSeed.UnconfirmedExplorer;
        using var client = Factory.CreateClient();
        var token = AccountLinkTokens.ForConfirmation(Factory, UserSeed.Explorer, TimeSpan.Zero);

        var response = await client.PostAsJsonAsync(ConfirmUrl, new ConfirmEmailDto(user.Id, token));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await IsConfirmedAsync(user.Id)).Should().BeFalse();
    }

    // The rule is about the second use, so the first one belongs to Arrange.
    [Fact]
    public async Task Confirmation_link_works_only_once()
    {
        var user = UserSeed.UnconfirmedExplorer;
        using var client = Factory.CreateClient();
        var request = new ConfirmEmailDto(user.Id, AccountLinkTokens.ForConfirmation(Factory, user, TimeSpan.Zero));
        (await client.PostAsJsonAsync(ConfirmUrl, request)).EnsureSuccessStatusCode();

        var response = await client.PostAsJsonAsync(ConfirmUrl, request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Unconfirmed_user_gets_a_new_link_on_request()
    {
        var user = UserSeed.UnconfirmedExplorer;
        using var client = Factory.CreateClientFor(user.Id, "explorer");

        var response = await client.PostAsync(ResendUrl, null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var message = await Factory.Emails.WaitForMessageToAsync(user.Email!);
        message.Body.Should().Contain("/confirm-email?");
    }

    [Fact]
    public async Task Confirmed_user_cannot_ask_for_a_new_link()
    {
        using var client = Factory.CreateClientFor(UserSeed.Explorer.Id, "explorer");

        var response = await client.PostAsync(ResendUrl, null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Visitor_cannot_ask_for_a_new_link()
    {
        using var client = Factory.CreateClient();

        var response = await client.PostAsync(ResendUrl, null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task User_sees_that_the_address_is_not_confirmed()
    {
        var user = UserSeed.UnconfirmedExplorer;
        using var client = Factory.CreateClientFor(user.Id, "explorer");

        var account = await client.GetFromJsonAsync<AccountDto>("/api/identity/account");

        account.Should().Be(new AccountDto(user.Email!, false));
    }

    private async Task<bool> IsConfirmedAsync(Guid userId)
    {
        using var context = Factory.CreateContext<IdentityModuleDbContext>();
        return await context.Users.Where(user => user.Id == userId).Select(user => user.EmailConfirmed).SingleAsync();
    }
}
