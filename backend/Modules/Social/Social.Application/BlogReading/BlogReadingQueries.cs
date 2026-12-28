using Exploration.Contracts;
using Identity.Contracts;
using Shared.Domain;
using Shared.Domain.Exceptions;
using Social.Application.Blogs;
using Social.Application.Profiles;
using Social.Domain.Blogs;

namespace Social.Application.BlogReading;

public sealed class BlogReadingQueries
{
    private readonly IBlogReadRepository _blogReadRepository;
    private readonly IProfileReadRepository _profileReadRepository;
    private readonly IIdentityApi _identityApi;
    private readonly IExplorationApi _explorationApi;

    public BlogReadingQueries(IBlogReadRepository blogReadRepository, IProfileReadRepository profileReadRepository, IIdentityApi identityApi, IExplorationApi explorationApi)
    {
        _blogReadRepository = blogReadRepository;
        _profileReadRepository = profileReadRepository;
        _identityApi = identityApi;
        _explorationApi = explorationApi;
    }

    public async Task<BlogDto> GetByIdAsync(Guid id, Guid currentUserId)
    {
        var blog = await _blogReadRepository.GetByIdAsync(id, currentUserId);
        if (blog is null || blog.Status == BlogStatus.Draft)
        {
            throw new NotFoundException($"Blog {id} does not exist.");
        }

        blog = blog with { Comments = await WithAuthorNamesAsync(blog.Comments) };
        return (await WithAuthorDisplayNamesAsync(await WithTourNamesAsync([blog])))[0];
    }

    // Each blog's author name is Identity's to tell, fetched in a single batch by author ID, the
    // same way comment author names and tour names are resolved.
    private async Task<List<BlogDto>> WithAuthorDisplayNamesAsync(List<BlogDto> blogs)
    {
        var authorIds = blogs.Select(blog => blog.AuthorId).Distinct().ToList();
        if (authorIds.Count == 0)
        {
            return blogs;
        }

        var names = await _identityApi.GetDisplayNamesAsync(authorIds);
        var namesById = names.ToDictionary(name => name.UserId, name => name.DisplayName);

        return blogs
            .Select(blog => blog with { AuthorDisplayName = namesById.GetValueOrDefault(blog.AuthorId, "") })
            .ToList();
    }

    private async Task<List<CommentDto>> WithAuthorNamesAsync(List<CommentDto> comments)
    {
        var userIds = comments.Select(comment => comment.UserId).Distinct().ToList();
        var names = await _identityApi.GetDisplayNamesAsync(userIds);
        var namesById = names.ToDictionary(name => name.UserId, name => name.DisplayName);

        return comments
            .Select(comment => comment with { AuthorDisplayName = namesById.GetValueOrDefault(comment.UserId, "") })
            .ToList();
    }

    // The tour name is Exploration's to tell; it is fetched in a single batch by tour ID, the
    // same way comment author names come from IIdentityApi.
    private async Task<List<BlogDto>> WithTourNamesAsync(List<BlogDto> blogs)
    {
        var tourIds = blogs
            .Where(blog => blog.TourId is not null)
            .Select(blog => blog.TourId!.Value)
            .Distinct()
            .ToList();
        if (tourIds.Count == 0)
        {
            return blogs;
        }

        var names = await _explorationApi.GetTourNamesAsync(tourIds);
        var namesById = names.ToDictionary(name => name.TourId, name => name.Name);

        return blogs
            .Select(blog => blog.TourId is not null
                ? blog with { TourName = namesById.GetValueOrDefault(blog.TourId.Value) }
                : blog)
            .ToList();
    }

    public async Task<PageResult<BlogDto>> GetPublishedAsync(int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var result = await _blogReadRepository.GetPublishedAsync(page, pageSize);
        return result with { Items = await WithAuthorDisplayNamesAsync(await WithTourNamesAsync(result.Items)) };
    }

    // Highlighted (P1/P2): the tour's published blogs whose author the current user both follows
    // and has completed the tour. Exploration tells which of the followed users completed it; the
    // follow relation is Social's own.
    public async Task<TourBlogsDto> GetByTourAsync(Guid tourId, Guid currentUserId, int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var result = await _blogReadRepository.GetByTourAsync(tourId, page, pageSize);
        var blogs = result with { Items = await WithAuthorDisplayNamesAsync(await WithTourNamesAsync(result.Items)) };

        var followingIds = await _profileReadRepository.GetFollowingIdsAsync(currentUserId);
        var completerIds = followingIds.Count == 0
            ? []
            : await _explorationApi.GetTourCompletersAsync(tourId, followingIds);
        var highlighted = completerIds.Count == 0
            ? []
            : await WithAuthorDisplayNamesAsync(await WithTourNamesAsync(await _blogReadRepository.GetPublishedByTourAndAuthorsAsync(tourId, completerIds)));

        var tourNames = await _explorationApi.GetTourNamesAsync([tourId]);
        var tourName = tourNames.FirstOrDefault(name => name.TourId == tourId)?.Name;

        return new TourBlogsDto(tourName, highlighted, blogs);
    }
}
