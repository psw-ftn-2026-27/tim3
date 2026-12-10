using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Exploration.Domain.Reviews;

// One tourist's review of one tour. The tour and the tourist are referred to by ID only.
public sealed class Review : AggregateRoot
{
    private readonly List<ReviewImage> _images = [];

    public Guid TourId { get; private set; }
    public Guid TouristId { get; private set; }
    public Rating Rating { get; private set; }
    public string Comment { get; private set; }
    public IReadOnlyList<ReviewImage> Images => _images;
    public DateTime CreatedAt { get; private set; }
    public DateTime? LastEditedAt { get; private set; }
    public double CompletionPercentage { get; private set; }

    private Review()
    {
        Rating = null!;
        Comment = null!;
    }

    public Review(Guid tourId, Guid touristId, Rating rating, string comment, List<ReviewImage> images,
        DateTime createdAt, double completionPercentage) : base(Guid.NewGuid())
    {
        EnsureComment(comment);

        TourId = tourId;
        TouristId = touristId;
        Rating = rating;
        Comment = comment;
        _images.AddRange(images);
        CreatedAt = createdAt;
        CompletionPercentage = completionPercentage;
    }

    // The completion percentage stays as it was when the review was written.
    public void Edit(Rating rating, string comment, List<ReviewImage> images, DateTime editedAt)
    {
        EnsureComment(comment);

        Rating = rating;
        Comment = comment;
        _images.Clear();
        _images.AddRange(images);
        LastEditedAt = editedAt;
    }

    private static void EnsureComment(string comment)
    {
        if (string.IsNullOrWhiteSpace(comment))
        {
            throw new DomainException("A review requires a comment.");
        }
    }
}
