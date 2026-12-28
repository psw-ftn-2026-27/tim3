using Social.Domain.Blogs;

namespace Social.Application.Blogs;

public sealed record BlogDto(
    Guid Id,
    Guid AuthorId,
    string AuthorDisplayName,
    string Title,
    string Description,
    DateTime CreatedAt,
    DateTime LastModifiedAt,
    List<string> Images,
    BlogStatus Status,
    List<CommentDto> Comments,
    VoteType? CurrentUserVote,
    int Score,
    Guid? TourId,
    string? TourName);
