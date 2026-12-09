using Exploration.Contracts;
using Shared.Domain.Exceptions;
using Social.Application.Blogs;

namespace Social.Application.BlogAuthoring;

public sealed class BlogAuthoringQueries
{
    private readonly IBlogReadRepository _blogReadRepository;
    private readonly IExplorationApi _explorationApi;

    public BlogAuthoringQueries(IBlogReadRepository blogReadRepository, IExplorationApi explorationApi)
    {
        _blogReadRepository = blogReadRepository;
        _explorationApi = explorationApi;
    }

    public Task<List<BlogDto>> GetByAuthorAsync(Guid authorId)
    {
        return _blogReadRepository.GetByAuthorAsync(authorId);
    }

    public async Task<BlogDto> GetOwnByIdAsync(Guid blogId, Guid authorId)
    {
        var blog = await _blogReadRepository.GetByIdAsync(blogId, authorId);
        if (blog is null || blog.AuthorId != authorId)
        {
            throw new NotFoundException($"Blog {blogId} does not exist.");
        }

        // The edit form shows the linked tour by name, so it is resolved here the same way the
        // public views do; the name comes from Exploration even if the tour is no longer available.
        if (blog.TourId is not null)
        {
            var names = await _explorationApi.GetTourNamesAsync([blog.TourId.Value]);
            blog = blog with { TourName = names.FirstOrDefault()?.Name };
        }

        return blog;
    }
}
