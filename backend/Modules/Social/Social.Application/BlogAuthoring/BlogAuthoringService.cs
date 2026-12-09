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
        var tourAvailable = await IsTourAvailableAsync(dto.TourId);

        var blog = new Blog(authorId, dto.Title, dto.Description, dto.Images, dto.TourId, tourAvailable);

        _blogRepository.Add(blog);
        await _unitOfWork.SaveChangesAsync();

        return _mapper.Map<BlogDto>(blog);
    }

    public async Task UpdateAsync(Guid blogId, Guid authorId, UpdateBlogDto dto)
    {
        var blog = await GetOwnedBlogAsync(blogId, authorId);

        // Ask Exploration only when the link changes to a tour; keeping or clearing it needs no
        // check, so a blog whose tour later became unavailable stays editable. The aggregate enforces P2.
        var tourAvailable = dto.TourId == blog.TourId || await IsTourAvailableAsync(dto.TourId);

        blog.Update(dto.Title, dto.Description, dto.Images, dto.TourId, tourAvailable);
        await _unitOfWork.SaveChangesAsync();
    }

    // Exploration owns tour availability (P2); the aggregate cannot ask it, so the service fetches
    // the answer and passes it on. A blog with no tour is always allowed.
    private async Task<bool> IsTourAvailableAsync(Guid? tourId)
    {
        return tourId is null || await _explorationApi.GetTourAvailabilityAsync(tourId.Value);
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
