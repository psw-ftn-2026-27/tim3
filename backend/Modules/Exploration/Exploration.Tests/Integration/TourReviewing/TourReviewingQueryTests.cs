using System.Net;
using System.Net.Http.Json;
using Exploration.Application.TourReviewing;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Integration.TourReviewing;

public class TourReviewingQueryTests : BaseIntegrationTest
{
    public TourReviewingQueryTests(ExplorationApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Tourist_sees_the_average_count_distribution_and_reviews_of_a_published_tour_with_only_their_own_marked_as_theirs()
    {
        var tour = TourSeed.PublishedOldTownWithHiddenMiddleKeyPoint;
        var seeded = ReviewSeed.All.Where(review => review.TourId == tour.Id).ToList();
        using var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");

        var reviews = await client.GetFromJsonAsync<TourReviewsDto>(ReviewsUrl(tour.Id), JsonOptions);

        reviews!.AverageRating.Should().BeApproximately(seeded.Average(review => review.Rating.Value), 0.0001);
        reviews.ReviewCount.Should().Be(seeded.Count);
        reviews.RatingCounts.Should().BeEquivalentTo(
            Enumerable.Range(1, 5).Select(rating => new RatingCountDto(rating, seeded.Count(review => review.Rating.Value == rating))));
        reviews.Reviews.Should().BeEquivalentTo(seeded.Select(review => new
        {
            review.Id,
            review.TouristId,
            Rating = review.Rating.Value,
            review.Comment,
            Images = review.Images.Select(image => image.Address),
            review.CreatedAt,
            review.LastEditedAt,
            review.CompletionPercentage,
            IsMine = review.TouristId == WellKnownUsers.ThirdExplorer
        }));
        reviews.Reviews.Should().OnlyContain(review => review.TouristName == "Unknown user");
    }

    [Fact]
    public async Task Published_tour_without_reviews_has_no_average_and_only_zeros_in_the_distribution()
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.FifthExplorer, "explorer");

        var reviews = await client.GetFromJsonAsync<TourReviewsDto>(ReviewsUrl(TourSeed.PublishedMonasteries.Id), JsonOptions);

        reviews!.AverageRating.Should().BeNull();
        reviews.ReviewCount.Should().Be(0);
        reviews.RatingCounts.Select(count => count.Rating).Should().BeEquivalentTo(Enumerable.Range(1, 5));
        reviews.RatingCounts.Should().OnlyContain(count => count.Count == 0);
        reviews.Reviews.Should().BeEmpty();
    }

    [Theory]
    [InlineData("author")]
    [InlineData("buyer")]
    public async Task Author_and_buyer_see_the_reviews_of_an_archived_tour(string viewer)
    {
        var tour = TourSeed.ArchivedHomesteads;
        var userId = viewer == "author" ? tour.AuthorId : TourPurchaseTokenSeed.ArchivedFreeTourForSecondExplorer.BuyerId;
        var seeded = ReviewSeed.All.Where(review => review.TourId == tour.Id).ToList();
        using var client = Factory.CreateClientFor(userId, "explorer");

        var reviews = await client.GetFromJsonAsync<TourReviewsDto>(ReviewsUrl(tour.Id), JsonOptions);

        reviews!.ReviewCount.Should().Be(seeded.Count);
        reviews.Reviews.Select(review => review.Id).Should().BeEquivalentTo(seeded.Select(review => review.Id));
    }

    [Theory]
    [InlineData("draft")]
    [InlineData("archived")]
    [InlineData("missing")]
    public async Task Reviews_of_a_tour_the_user_cannot_see_are_not_found(string tourKind)
    {
        var tourId = tourKind switch
        {
            "draft" => TourSeed.SecondExplorersTrail.Id,
            "archived" => TourSeed.ArchivedHomesteads.Id,
            _ => Guid.NewGuid()
        };
        using var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");

        var response = await client.GetAsync(ReviewsUrl(tourId));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Anonymous_user_cannot_see_the_reviews_of_a_tour()
    {
        using var client = Factory.CreateClient();

        var response = await client.GetAsync(ReviewsUrl(TourSeed.PublishedOldTownWithHiddenMiddleKeyPoint.Id));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    private static string ReviewsUrl(Guid tourId)
    {
        return $"/api/exploration/tours/{tourId}/reviews";
    }
}
