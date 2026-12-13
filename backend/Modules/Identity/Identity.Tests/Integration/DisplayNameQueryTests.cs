using FluentAssertions;
using Identity.Contracts;
using Identity.Tests.Integration.Seeds;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Identity.Tests.Integration;

public sealed class DisplayNameQueryTests : BaseIntegrationTest
{
    public DisplayNameQueryTests(IdentityApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Names_of_users_partly_requested_before_are_all_returned_and_an_unknown_user_is_left_out()
    {
        using var scope = Factory.Services.CreateScope();
        var identityApi = scope.ServiceProvider.GetRequiredService<IIdentityApi>();
        await identityApi.GetDisplayNamesAsync([UserSeed.Explorer.Id]);
        var unknownUserId = Guid.NewGuid();

        var displayNames = await identityApi.GetDisplayNamesAsync([UserSeed.Explorer.Id, UserSeed.SecondExplorer.Id, unknownUserId]);

        displayNames.Should().BeEquivalentTo(
        [
            new UserDisplayName(UserSeed.Explorer.Id, "explorer"),
            new UserDisplayName(UserSeed.SecondExplorer.Id, "second.explorer")
        ]);
    }
}
