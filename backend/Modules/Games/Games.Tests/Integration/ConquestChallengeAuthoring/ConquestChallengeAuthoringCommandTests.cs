using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Application;
using Games.Application.QuizAuthoring;
using Games.Application.Quizzes;
using Games.Infrastructure.Persistence;
using Games.Tests.Integration.Seeds;
using Microsoft.Extensions.DependencyInjection;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.ConquestChallengeAuthoring;

public class ConquestChallengeAuthoringCommandTests : BaseIntegrationTest
{
    public ConquestChallengeAuthoringCommandTests(GamesApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Administrator_uses_a_quiz_for_conquest_and_the_mark_is_saved()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PutAsync($"/api/games/conquest/quizzes/{QuizSeed.ReadyToPublishCathedralQuiz.Id}", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.Quizzes.Single(quiz => quiz.Id == QuizSeed.ReadyToPublishCathedralQuiz.Id);
        stored.IsForConquest.Should().BeTrue();
    }

    [Fact]
    public async Task Quiz_in_a_chain_rejected_by_the_domain_stays_out_of_conquest()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PutAsync($"/api/games/conquest/quizzes/{QuizSeed.DraftNoviSadWeekChainQuiz.Id}", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.Quizzes.Single(quiz => quiz.Id == QuizSeed.DraftNoviSadWeekChainQuiz.Id);
        stored.IsForConquest.Should().BeFalse();
    }

    [Fact]
    public async Task Removal_of_the_location_is_refused_when_the_quiz_is_marked_for_conquest_at_the_same_time()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        using var scope = Factory.Services.CreateScope();
        var quizRepository = scope.ServiceProvider.GetRequiredService<IQuizRepository>();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var quiz = await quizRepository.GetByIdAsync(QuizSeed.ReadyToPublishCathedralQuiz.Id);
        quiz!.UpdateDetails(quiz.Details, null);

        // The other administrator marks the quiz after it was read here and before the removal is saved.
        var response = await client.PutAsync($"/api/games/conquest/quizzes/{quiz.Id}", null);
        var save = () => unitOfWork.SaveChangesAsync();

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        await save.Should().ThrowAsync<DomainException>();
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.Quizzes.Single(stored => stored.Id == quiz.Id);
        stored.IsForConquest.Should().BeTrue();
        stored.Location.Should().NotBeNull();
    }

    [Fact]
    public async Task Mark_for_conquest_is_refused_when_the_location_of_the_quiz_is_removed_at_the_same_time()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        using var scope = Factory.Services.CreateScope();
        var quizRepository = scope.ServiceProvider.GetRequiredService<IQuizRepository>();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var quiz = await quizRepository.GetByIdAsync(QuizSeed.ReadyToPublishCathedralQuiz.Id);
        quiz!.UseForConquest();

        // The other administrator removes the location after the quiz was read here and before the mark is saved.
        var response = await client.PutAsJsonAsync($"/api/games/quizzes/{quiz.Id}",
            new UpdateQuizDetailsDto(quiz.Details.Title, quiz.Details.Description, quiz.Details.ExperiencePoints, null));
        var save = () => unitOfWork.SaveChangesAsync();

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        await save.Should().ThrowAsync<DomainException>();
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.Quizzes.Single(stored => stored.Id == quiz.Id);
        stored.IsForConquest.Should().BeFalse();
        stored.Location.Should().BeNull();
    }

    [Fact]
    public async Task Use_of_a_missing_quiz_for_conquest_is_rejected()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var missingId = Guid.NewGuid();
        int conquestCount;
        using (var arrangeContext = Factory.CreateContext<GamesDbContext>())
        {
            conquestCount = arrangeContext.Quizzes.Count(quiz => quiz.IsForConquest);
        }

        var response = await client.PutAsync($"/api/games/conquest/quizzes/{missingId}", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.Quizzes.Count(quiz => quiz.IsForConquest).Should().Be(conquestCount);
    }

    [Fact]
    public async Task Anonymous_user_cannot_use_a_quiz_for_conquest()
    {
        var client = Factory.CreateClient();

        var response = await client.PutAsync($"/api/games/conquest/quizzes/{QuizSeed.ReadyToPublishCathedralQuiz.Id}", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Explorer_cannot_use_a_quiz_for_conquest()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PutAsync($"/api/games/conquest/quizzes/{QuizSeed.ReadyToPublishCathedralQuiz.Id}", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Administrator_removes_a_quiz_from_conquest_and_the_removal_is_saved()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.DeleteAsync($"/api/games/conquest/quizzes/{QuizSeed.PublishedConquestGalleryQuizInOldTown.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.Quizzes.Single(quiz => quiz.Id == QuizSeed.PublishedConquestGalleryQuizInOldTown.Id);
        stored.IsForConquest.Should().BeFalse();
    }

    [Fact]
    public async Task Removal_of_a_missing_quiz_from_conquest_is_rejected()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var missingId = Guid.NewGuid();
        int conquestCount;
        using (var arrangeContext = Factory.CreateContext<GamesDbContext>())
        {
            conquestCount = arrangeContext.Quizzes.Count(quiz => quiz.IsForConquest);
        }

        var response = await client.DeleteAsync($"/api/games/conquest/quizzes/{missingId}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.Quizzes.Count(quiz => quiz.IsForConquest).Should().Be(conquestCount);
    }

    [Fact]
    public async Task Anonymous_user_cannot_remove_a_quiz_from_conquest()
    {
        var client = Factory.CreateClient();

        var response = await client.DeleteAsync($"/api/games/conquest/quizzes/{QuizSeed.PublishedConquestGalleryQuizInOldTown.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Explorer_cannot_remove_a_quiz_from_conquest()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.DeleteAsync($"/api/games/conquest/quizzes/{QuizSeed.PublishedConquestGalleryQuizInOldTown.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Administrator_uses_a_location_challenge_for_conquest_and_the_mark_is_saved()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PutAsync($"/api/games/conquest/location-challenges/{LocationChallengeSeed.SecretsOfTheFortress.Id}", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.LocationChallenges.Single(challenge => challenge.Id == LocationChallengeSeed.SecretsOfTheFortress.Id);
        stored.IsForConquest.Should().BeTrue();
    }

    [Fact]
    public async Task Location_challenge_in_a_chain_rejected_by_the_domain_stays_out_of_conquest()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PutAsync($"/api/games/conquest/location-challenges/{LocationChallengeSeed.NoviSadWeekChainHiddenSquares.Id}", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.LocationChallenges.Single(challenge => challenge.Id == LocationChallengeSeed.NoviSadWeekChainHiddenSquares.Id);
        stored.IsForConquest.Should().BeFalse();
    }

    [Fact]
    public async Task Use_of_a_missing_location_challenge_for_conquest_is_rejected()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var missingId = Guid.NewGuid();
        int conquestCount;
        using (var arrangeContext = Factory.CreateContext<GamesDbContext>())
        {
            conquestCount = arrangeContext.LocationChallenges.Count(challenge => challenge.IsForConquest);
        }

        var response = await client.PutAsync($"/api/games/conquest/location-challenges/{missingId}", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.LocationChallenges.Count(challenge => challenge.IsForConquest).Should().Be(conquestCount);
    }

    [Fact]
    public async Task Anonymous_user_cannot_use_a_location_challenge_for_conquest()
    {
        var client = Factory.CreateClient();

        var response = await client.PutAsync($"/api/games/conquest/location-challenges/{LocationChallengeSeed.SecretsOfTheFortress.Id}", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Explorer_cannot_use_a_location_challenge_for_conquest()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PutAsync($"/api/games/conquest/location-challenges/{LocationChallengeSeed.SecretsOfTheFortress.Id}", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Administrator_removes_a_location_challenge_from_conquest_and_the_removal_is_saved()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.DeleteAsync($"/api/games/conquest/location-challenges/{LocationChallengeSeed.ConquestCourtyardsInOldTown.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.LocationChallenges.Single(challenge => challenge.Id == LocationChallengeSeed.ConquestCourtyardsInOldTown.Id);
        stored.IsForConquest.Should().BeFalse();
    }

    [Fact]
    public async Task Removal_of_a_missing_location_challenge_from_conquest_is_rejected()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var missingId = Guid.NewGuid();
        int conquestCount;
        using (var arrangeContext = Factory.CreateContext<GamesDbContext>())
        {
            conquestCount = arrangeContext.LocationChallenges.Count(challenge => challenge.IsForConquest);
        }

        var response = await client.DeleteAsync($"/api/games/conquest/location-challenges/{missingId}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.LocationChallenges.Count(challenge => challenge.IsForConquest).Should().Be(conquestCount);
    }

    [Fact]
    public async Task Anonymous_user_cannot_remove_a_location_challenge_from_conquest()
    {
        var client = Factory.CreateClient();

        var response = await client.DeleteAsync($"/api/games/conquest/location-challenges/{LocationChallengeSeed.ConquestCourtyardsInOldTown.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Explorer_cannot_remove_a_location_challenge_from_conquest()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.DeleteAsync($"/api/games/conquest/location-challenges/{LocationChallengeSeed.ConquestCourtyardsInOldTown.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
