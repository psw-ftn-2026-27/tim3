using AutoMapper;
using Social.Application.Blogs;
using Social.Domain.Blogs;

namespace Social.Application;

public sealed class SocialMapperProfile : Profile
{
    public SocialMapperProfile()
    {
        CreateMap<Blog, BlogDto>()
            .ForCtorParam(nameof(BlogDto.AuthorDisplayName), options => options.MapFrom(_ => string.Empty))
            .ForCtorParam(nameof(BlogDto.CurrentUserVote), options => options.MapFrom(_ => (VoteType?)null))
            .ForCtorParam(nameof(BlogDto.Score), options => options.MapFrom(blog => blog.Votes.Count(vote => vote.VoteType == VoteType.Up) - blog.Votes.Count(vote => vote.VoteType == VoteType.Down)))
            .ForCtorParam(nameof(BlogDto.TourName), options => options.MapFrom(_ => (string?)null));
        CreateMap<Comment, CommentDto>()
            .ForCtorParam(nameof(CommentDto.AuthorDisplayName), options => options.MapFrom(_ => string.Empty));
    }
}
