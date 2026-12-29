using Games.Tests.Integration.Seeds;
using Identity.Contracts;

namespace Games.Tests.Integration;

// Stands in for Identity at the contract boundary, so Games' tests control the display names without
// seeding another module's database. Mirrors the real contract's semantics: an unknown user has no name
// in the answer. The methods Games does not call are not supported.
public sealed class FakeIdentityApi : IIdentityApi
{
    public Task<List<UserDisplayName>> GetDisplayNamesAsync(List<Guid> userIds)
    {
        return Task.FromResult(DisplayNameStubSeed.All.Where(name => userIds.Contains(name.UserId)).ToList());
    }

    public Task<UserSearchResult> SearchUsersAsync(string text, Guid excludedUserId, int page, int pageSize) =>
        throw new NotSupportedException();

    public Task<UserSearchResult> SearchAllUsersAsync(string text, int page, int pageSize) =>
        throw new NotSupportedException();

    public Task<bool> ExistsAsync(Guid userId) => throw new NotSupportedException();

    public Task<bool> IsExplorerAsync(Guid userId) => throw new NotSupportedException();

    public Task<bool> IsEmailConfirmedAsync(Guid userId) => throw new NotSupportedException();
}
