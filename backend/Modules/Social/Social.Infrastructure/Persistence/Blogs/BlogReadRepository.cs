using Microsoft.EntityFrameworkCore;
using Shared.Domain;
using Social.Application.Blogs;
using Social.Domain.Blogs;

namespace Social.Infrastructure.Persistence.Blogs;

internal sealed class BlogReadRepository : IBlogReadRepository
{
    private readonly SocialDbContext _dbContext;

    public BlogReadRepository(SocialDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<BlogDto?> GetByIdAsync(Guid id, Guid currentUserId)
    {
        return ProjectToDtos(_dbContext.Blogs.Where(blog => blog.Id == id), currentUserId).FirstOrDefaultAsync();
    }

    public Task<List<BlogDto>> GetByAuthorAsync(Guid authorId)
    {
        return ProjectToDtos(_dbContext.Blogs.Where(blog => blog.AuthorId == authorId), Guid.Empty).ToListAsync();
    }

    public async Task<PageResult<BlogDto>> GetPublishedAsync(int page, int pageSize)
    {
        var published = _dbContext.Blogs
            .Where(blog => blog.Status == BlogStatus.Published || blog.Status == BlogStatus.Closed)
            .OrderByDescending(blog => blog.CreatedAt);

        var totalCount = await published.CountAsync();
        var items = await ProjectToDtos(published, Guid.Empty)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PageResult<BlogDto>(items, totalCount);
    }

    public async Task<PageResult<BlogDto>> GetByTourAsync(Guid tourId, int page, int pageSize)
    {
        var forTour = _dbContext.Blogs
            .Where(blog => blog.TourId == tourId && (blog.Status == BlogStatus.Published || blog.Status == BlogStatus.Closed))
            .OrderByDescending(blog => blog.CreatedAt);

        var totalCount = await forTour.CountAsync();
        var items = await ProjectToDtos(forTour, Guid.Empty)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PageResult<BlogDto>(items, totalCount);
    }

    public Task<List<BlogDto>> GetPublishedByTourAndAuthorsAsync(Guid tourId, List<Guid> authorIds)
    {
        var highlighted = _dbContext.Blogs
            .Where(blog => blog.TourId == tourId
                && (blog.Status == BlogStatus.Published || blog.Status == BlogStatus.Closed)
                && authorIds.Contains(blog.AuthorId))
            .OrderByDescending(blog => blog.CreatedAt);

        return ProjectToDtos(highlighted, Guid.Empty).ToListAsync();
    }

    private static IQueryable<BlogDto> ProjectToDtos(IQueryable<Blog> blogs, Guid currentUserId)
    {
        return blogs
            .Select(blog => new BlogDto(
                blog.Id,
                blog.AuthorId,
                "",
                blog.Title,
                blog.Description,
                blog.CreatedAt,
                blog.LastModifiedAt,
                blog.Images,
                blog.Status,
                blog.Comments
                    .Select(comment => new CommentDto(comment.Id, comment.UserId, comment.Text, comment.CreatedAt, "", comment.LastModifiedAt, comment.CreatedAt.AddMinutes(Comment.EditWindow.TotalMinutes)))
                    .ToList(),
                blog.Votes
                    .Where(vote => vote.UserId == currentUserId)
                    .Select(vote => (VoteType?)vote.VoteType)
                    .FirstOrDefault(),
                blog.Votes.Count(vote => vote.VoteType == VoteType.Up) - blog.Votes.Count(vote => vote.VoteType == VoteType.Down),
                blog.TourId,
                null));
    }
}
