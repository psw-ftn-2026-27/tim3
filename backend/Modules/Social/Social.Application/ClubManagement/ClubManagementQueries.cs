using Shared.Domain;
using Social.Application.Clubs;

namespace Social.Application.ClubManagement;

public sealed class ClubManagementQueries
{
    private readonly IClubReadRepository _clubReadRepository;

    public ClubManagementQueries(IClubReadRepository clubReadRepository)
    {
        _clubReadRepository = clubReadRepository;
    }

    // The user's own clubs come first, then the others, each part by name. The order is set before
    // paging, so a page never mixes them out of order.
    public Task<PageResult<ClubDto>> GetPageAsync(Guid userId, int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        return _clubReadRepository.GetPageAsync(userId, page, pageSize);
    }
}
