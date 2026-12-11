using Exploration.Domain.Reviews;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Exploration.Infrastructure.Persistence.Reviews;

internal static class ReviewConfiguration
{
    public static void ConfigureReviews(this ModelBuilder modelBuilder)
    {
        ConfigureReview(modelBuilder.Entity<Review>());
    }

    private static void ConfigureReview(EntityTypeBuilder<Review> builder)
    {
        // A tourist reviews a tour at most once, even when two requests arrive at the same time.
        builder.HasIndex(review => new { review.TourId, review.TouristId }).IsUnique();

        builder.OwnsOne(review => review.Rating);
        builder.Navigation(review => review.Rating).IsRequired();

        builder.OwnsMany(review => review.Images, images =>
        {
            images.ToJson();
        });
    }
}
