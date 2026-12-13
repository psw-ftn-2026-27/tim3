using Shared.Domain;
using Social.Application.Blogs;

namespace Social.Application.BlogReading;

public sealed record TourBlogsDto(
    string? TourName,
    List<BlogDto> Highlighted,
    PageResult<BlogDto> Blogs);
