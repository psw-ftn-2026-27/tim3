using Exploration.Domain.Reviews;
using FluentAssertions;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Unit.Reviews;

public class ReviewTests
{
    private static readonly DateTime CreatedAt = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);

    private static Review CreateReview() =>
        new(Guid.NewGuid(), WellKnownUsers.Explorer, new Rating(4), "Lepa tura.",
            [new ReviewImage("https://example.com/reviews/first.jpg")], CreatedAt, 60);

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Review_without_a_comment_cannot_be_created(string comment)
    {
        var creation = () => new Review(Guid.NewGuid(), WellKnownUsers.Explorer, new Rating(4), comment, [], CreatedAt, 60);

        creation.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Review_cannot_be_edited_to_have_no_comment(string comment)
    {
        var review = CreateReview();

        var editing = () => review.Edit(new Rating(2), comment, [], CreatedAt.AddDays(1));

        editing.Should().Throw<DomainException>();
    }

    [Fact]
    public void Edited_review_has_the_new_rating_comment_images_and_edit_time_but_keeps_its_completion()
    {
        var review = CreateReview();
        var editedAt = CreatedAt.AddDays(1);

        review.Edit(new Rating(2), "Ipak prosečna tura.", [new ReviewImage("https://example.com/reviews/second.jpg")], editedAt);

        review.Rating.Should().Be(new Rating(2));
        review.Comment.Should().Be("Ipak prosečna tura.");
        review.Images.Should().Equal(new ReviewImage("https://example.com/reviews/second.jpg"));
        review.LastEditedAt.Should().Be(editedAt);
        review.CreatedAt.Should().Be(CreatedAt);
        review.CompletionPercentage.Should().Be(60);
    }
}
