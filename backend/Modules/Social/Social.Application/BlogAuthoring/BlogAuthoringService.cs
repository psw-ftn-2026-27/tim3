using AutoMapper;
using Exploration.Contracts;
using Shared.Domain.Exceptions;
using Social.Application.Blogs;
using Social.Domain.Blogs;

namespace Social.Application.BlogAuthoring;

public sealed class BlogAuthoringService
{
    private readonly IBlogRepository _blogRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly IExplorationApi _explorationApi;

    public BlogAuthoringService(IBlogRepository blogRepository, IUnitOfWork unitOfWork, IMapper mapper, IExplorationApi explorationApi)
    {
        _blogRepository = blogRepository;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _explorationApi = explorationApi;
    }

    public async Task<BlogDto> CreateAsync(Guid authorId, CreateBlogDto dto)
    {
        await EnsureTourIsAvailableAsync(dto.TourId);

        var blog = new Blog(authorId, dto.Title, dto.Description, dto.Images, dto.TourId);

        _blogRepository.Add(blog);
        await _unitOfWork.SaveChangesAsync();

        return _mapper.Map<BlogDto>(blog);
    }

    public async Task UpdateAsync(Guid blogId, Guid authorId, UpdateBlogDto dto)
    {
        await EnsureTourIsAvailableAsync(dto.TourId);

        var blog = await GetOwnedBlogAsync(blogId, authorId);

        blog.Update(dto.Title, dto.Description, dto.Images, dto.TourId);
        await _unitOfWork.SaveChangesAsync();
    }

    // P2 is not an aggregate invariant: only published tours may be linked, and the aggregate
    // cannot ask Exploration. The check runs here, before the blog is constructed or updated.
    private async Task EnsureTourIsAvailableAsync(Guid? tourId)
    {
        if (tourId is not null && !await _explorationApi.GetTourAvailabilityAsync(tourId.Value))
        {
            throw new DomainException("A blog can only be linked to a published tour.");
        }
    }

    public async Task PublishAsync(Guid blogId, Guid authorId)
    {
        var blog = await GetOwnedBlogAsync(blogId, authorId);

        blog.Publish();
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task ArchiveAsync(Guid blogId, Guid authorId)
    {
        var blog = await GetOwnedBlogAsync(blogId, authorId);

        blog.Archive();
        await _unitOfWork.SaveChangesAsync();
    }

    private async Task<Blog> GetOwnedBlogAsync(Guid blogId, Guid authorId)
    {
        var blog = await _blogRepository.GetByIdAsync(blogId);
        if (blog is null || blog.AuthorId != authorId)
        {
            throw new NotFoundException($"Blog {blogId} does not exist.");
        }
        return blog;
    }
}
