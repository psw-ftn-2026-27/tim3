using System.Net;
using System.Net.Http.Json;
using Exploration.Application.TourReviewing;
using Exploration.Infrastructure.Persistence;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Integration.TourReviewing;

public class TourReviewingCommandTests : BaseIntegrationTest
{
    private static readonly ReviewInputDto Input = new(3, "Kej je lep, ali je park bio zatvoren.", ["https://example.com/reviews/liman-park.jpg"]);

    public TourReviewingCommandTests(ExplorationApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Buyer_who_meets_the_conditions_leaves_a_review_with_the_completion_of_their_execution()
    {
        var tour = TourSeed.PublishedPaidLiman;
        var execution = TourExecutionSeed.ThirdExplorerAbandonedLimanPastTheLimanPark;
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");
        using var arrangeContext = Factory.CreateContext<ExplorationDbContext>();
        var reviewCountBefore = arrangeContext.Reviews.Count();

        var response = await client.PostAsJsonAsync(ReviewsUrl(tour.Id), Input);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.Reviews.Count().Should().Be(reviewCountBefore + 1);
        var stored = assertContext.Reviews.Single(row => row.TourId == tour.Id && row.TouristId == WellKnownUsers.ThirdExplorer);
        stored.Rating.Value.Should().Be(Input.Rating);
        stored.Comment.Should().Be(Input.Comment);
        stored.Images.Select(image => image.Address).Should().Equal(Input.Images);
        stored.CreatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(1));
        stored.LastEditedAt.Should().BeNull();
        stored.CompletionPercentage.Should().Be(execution.CompletionPercentage(tour.KeyPoints.Count));
    }

    [Fact]
    public async Task Tourist_edits_their_review_and_keeps_its_completion()
    {
        var review = ReviewSeed.ArchivedHomesteadsBySecondExplorerRatedFive;
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var response = await client.PutAsJsonAsync(MyReviewUrl(review.TourId), Input);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var stored = assertContext.Reviews.Single(row => row.Id == review.Id);
        stored.Rating.Value.Should().Be(Input.Rating);
        stored.Comment.Should().Be(Input.Comment);
        stored.Images.Select(image => image.Address).Should().Equal(Input.Images);
        stored.LastEditedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(1));
        stored.CreatedAt.Should().Be(review.CreatedAt);
        stored.CompletionPercentage.Should().Be(review.CompletionPercentage);
    }

    [Fact]
    public async Task Tourist_who_already_reviewed_the_tour_cannot_leave_another_review()
    {
        var review = ReviewSeed.ArchivedHomesteadsBySecondExplorerRatedFive;
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        using var arrangeContext = Factory.CreateContext<ExplorationDbContext>();
        var reviewCountBefore = arrangeContext.Reviews.Count();

        var response = await client.PostAsJsonAsync(ReviewsUrl(review.TourId), Input);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.Reviews.Count().Should().Be(reviewCountBefore);
    }

    [Fact]
    public async Task Review_the_tourist_has_not_written_cannot_be_edited()
    {
        var tour = TourSeed.PublishedPaidLiman;
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");

        var response = await client.PutAsJsonAsync(MyReviewUrl(tour.Id), Input);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.Reviews.Any(row => row.TourId == tour.Id && row.TouristId == WellKnownUsers.ThirdExplorer).Should().BeFalse();
    }

    [Fact]
    public async Task Anonymous_user_cannot_leave_a_review()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsJsonAsync(ReviewsUrl(TourSeed.PublishedPaidLiman.Id), Input);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_leave_a_review()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsJsonAsync(ReviewsUrl(TourSeed.PublishedPaidLiman.Id), Input);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Anonymous_user_cannot_edit_a_review()
    {
        var client = Factory.CreateClient();

        var response = await client.PutAsJsonAsync(MyReviewUrl(TourSeed.ArchivedHomesteads.Id), Input);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_edit_a_review()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PutAsJsonAsync(MyReviewUrl(TourSeed.ArchivedHomesteads.Id), Input);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    private static string ReviewsUrl(Guid tourId)
    {
        return $"/api/exploration/tours/{tourId}/reviews";
    }

    private static string MyReviewUrl(Guid tourId)
    {
        return $"/api/exploration/tours/{tourId}/reviews/mine";
    }
}
