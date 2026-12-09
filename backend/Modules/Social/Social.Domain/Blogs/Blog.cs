using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Social.Domain.Blogs;

public sealed class Blog : AggregateRoot
{
    public Guid AuthorId { get; private set; }
    public string Title { get; private set; }
    public string Description { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime LastModifiedAt { get; private set; }
    public List<string> Images { get; private set; }
    public Guid? TourId { get; private set; }
    public BlogStatus Status { get; private set; }
    private readonly List<Comment> _comments = [];
    public IReadOnlyList<Comment> Comments => _comments;
    private readonly List<Vote> _votes = [];
    public IReadOnlyList<Vote> Votes => _votes;

    private Blog()
    {
        Title = null!;
        Description = null!;
        Images = null!;
    }

    public Blog(Guid authorId, string title, string description, List<string>? images, Guid? tourId = null, bool tourAvailable = true)
        : base(Guid.NewGuid())
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new DomainException("A blog requires a title.");
        }
        if (string.IsNullOrWhiteSpace(description))
        {
            throw new DomainException("A blog requires a description.");
        }

        AuthorId = authorId;
        Title = title;
        Description = description;
        CreatedAt = DateTime.UtcNow;
        LastModifiedAt = CreatedAt;
        Images = images ?? [];
        SetTour(tourId, tourAvailable);
        Status = BlogStatus.Draft;
    }

    public void Update(string title, string description, List<string>? images, Guid? tourId = null, bool tourAvailable = true)
    {
        if (Status == BlogStatus.Closed)
        {
            throw new DomainException("An archived blog cannot be edited.");
        }
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new DomainException("A blog requires a title.");
        }
        if (string.IsNullOrWhiteSpace(description))
        {
            throw new DomainException("A blog requires a description.");
        }

        Title = title;
        Description = description;
        Images = images ?? [];
        SetTour(tourId, tourAvailable);
        LastModifiedAt = DateTime.UtcNow;
    }

    // P2: a blog may be linked only to an available (published) tour. The rule lives here, in the
    // aggregate, and is checked only when the link actually changes to a tour — keeping the current
    // link or clearing it needs no check, so a blog whose tour later became unavailable can still be
    // edited. The service supplies availability from Exploration; the aggregate decides.
    private void SetTour(Guid? tourId, bool tourAvailable)
    {
        if (tourId != TourId && tourId is not null && !tourAvailable)
        {
            throw new DomainException("A blog can only be linked to a published tour.");
        }

        TourId = tourId;
    }

    public void Publish()
    {
        if (Status != BlogStatus.Draft)
        {
            throw new DomainException("Only a draft blog can be published.");
        }

        Status = BlogStatus.Published;
    }

    public void Archive()
    {
        if (Status != BlogStatus.Published)
        {
            throw new DomainException("Only a published blog can be archived.");
        }

        Status = BlogStatus.Closed;
    }

    public void AddComment(Guid userId, string text)
    {
        EnsurePublished();

        _comments.Add(new Comment(userId, text));
    }

    public void UpdateComment(Guid commentId, Guid userId, string text, DateTime now)
    {
        EnsurePublished();

        GetOwnComment(commentId, userId).Update(text, now);
    }

    public void DeleteComment(Guid commentId, Guid userId, DateTime now)
    {
        EnsurePublished();

        var comment = GetOwnComment(commentId, userId);
        comment.EnsureWithinEditWindow(now);
        _comments.Remove(comment);
    }

    public void CastVote(Guid userId, VoteType type)
    {
        if (Status != BlogStatus.Published)
        {
            throw new DomainException("Voting is allowed only on a published blog.");
        }

        var existing = _votes.FirstOrDefault(vote => vote.UserId == userId);
        if (existing is null)
        {
            _votes.Add(new Vote(userId, type));
            return;
        }

        _votes.Remove(existing);
        if (existing.VoteType != type)
        {
            _votes.Add(new Vote(userId, type));
        }
    }

    private void EnsurePublished()
    {
        if (Status != BlogStatus.Published)
        {
            throw new DomainException("Comments are allowed only on a published blog.");
        }
    }

    private Comment GetOwnComment(Guid commentId, Guid userId)
    {
        var comment = _comments.FirstOrDefault(comment => comment.Id == commentId && comment.UserId == userId);
        if (comment is null)
        {
            throw new NotFoundException($"Comment {commentId} does not exist.");
        }
        return comment;
    }
}
