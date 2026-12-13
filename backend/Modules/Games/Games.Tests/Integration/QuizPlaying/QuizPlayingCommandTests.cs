using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.QuizPlaying;
using Games.Infrastructure.Persistence;
using Games.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.QuizPlaying;

public class QuizPlayingCommandTests : BaseIntegrationTest
{
    public QuizPlayingCommandTests(GamesApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Last_answer_of_the_first_pass_stores_the_participation_as_solved_with_its_experience()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var participation = QuizParticipationSeed.SynagogueBeforeLastAnswerOfFirstPass;
        var lastQuestion = QuizSeed.PublishedSynagogueQuiz.Questions[2];

        var response = await client.PostAsJsonAsync($"/api/games/quizzes/{participation.QuizId}/answers",
            new SubmitAnswerDto(lastQuestion.Id, 0));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.QuizParticipations.Single(stored => stored.Id == participation.Id);
        stored.SolvedAt.Should().NotBeNull();
        stored.ExperienceGained.Should().Be(QuizSeed.PublishedSynagogueQuiz.Details.ExperiencePoints * 2 / 3);
        stored.Answers.Should().Contain(answer => answer.QuestionId == lastQuestion.Id);
    }

    [Fact]
    public async Task Explorer_without_a_saved_total_who_solves_a_quiz_gets_it_as_the_sum_of_earlier_and_new_experience()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var participation = QuizParticipationSeed.SynagogueBeforeLastAnswerOfFirstPass;
        var lastQuestion = QuizSeed.PublishedSynagogueQuiz.Questions[2];
        var earlierExperience = QuizParticipationSeed.SolvedDanubeParkWithTwoCorrect.ExperienceGained!.Value
            + LocationChallengeParticipationSeed.ExplorerSolvedTheOldTown.ExperienceGained!.Value
            + SocialChallengeExecutionSeed.NoonOnTheSquareSolvedByExplorerAndSecondExplorer.Participants
                .Single(participant => participant.ExplorerId == WellKnownUsers.Explorer).ExperienceGained!.Value;
        var newExperience = QuizSeed.PublishedSynagogueQuiz.Details.ExperiencePoints * 2 / 3;

        var response = await client.PostAsJsonAsync($"/api/games/quizzes/{participation.QuizId}/answers",
            new SubmitAnswerDto(lastQuestion.Id, 0));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.ExplorerExperiences.Single(stored => stored.ExplorerId == WellKnownUsers.Explorer);
        stored.TotalExperience.Should().Be(earlierExperience + newExperience);
    }

    [Fact]
    public async Task Explorer_with_a_saved_total_who_solves_a_quiz_gets_the_new_experience_added_to_it()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var participation = QuizParticipationSeed.DanubeParkBeforeLastAnswerBySecondExplorer;
        var lastQuestion = QuizSeed.PublishedDanubeParkQuiz.Questions[2];
        var savedTotal = ExplorerExperienceSeed.SecondExplorerWithSavedTotal.TotalExperience;
        var newExperience = QuizSeed.PublishedDanubeParkQuiz.Details.ExperiencePoints * 2 / 3;

        var response = await client.PostAsJsonAsync($"/api/games/quizzes/{participation.QuizId}/answers",
            new SubmitAnswerDto(lastQuestion.Id, 0));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.ExplorerExperiences.Single(stored => stored.ExplorerId == WellKnownUsers.SecondExplorer);
        stored.TotalExperience.Should().Be(savedTotal + newExperience);
    }

    [Fact]
    public async Task Anonymous_user_cannot_answer_a_quiz_question()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsJsonAsync($"/api/games/quizzes/{QuizSeed.PublishedSynagogueQuiz.Id}/answers",
            new SubmitAnswerDto(QuizSeed.PublishedSynagogueQuiz.Questions[2].Id, 0));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_answer_a_quiz_question()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsJsonAsync($"/api/games/quizzes/{QuizSeed.PublishedSynagogueQuiz.Id}/answers",
            new SubmitAnswerDto(QuizSeed.PublishedSynagogueQuiz.Questions[2].Id, 0));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Anonymous_user_cannot_start_a_quiz()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync($"/api/games/quizzes/{QuizSeed.PublishedSynagogueQuiz.Id}/activate", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_start_a_quiz()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsync($"/api/games/quizzes/{QuizSeed.PublishedSynagogueQuiz.Id}/activate", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Quiz_from_a_chain_is_activated_and_solved_in_the_explorers_participation_in_the_thematic_challenge()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.NinthExplorer, "explorer");
        var hungary = ThematicChallengeSeed.PublishedCurrentHungaryMonth;
        var danubeQuiz = QuizSeed.PublishedHungaryMonthChainDanubeQuiz;

        var activation = await client.PostAsync($"/api/games/quizzes/{danubeQuiz.Id}/activate", null);
        using (var activatedContext = Factory.CreateContext<GamesDbContext>())
        {
            activation.StatusCode.Should().Be(HttpStatusCode.NoContent);
            activatedContext.ThematicChallengeParticipations.Single(participation =>
                participation.ExplorerId == WellKnownUsers.NinthExplorer && participation.ThematicChallengeId == hungary.Id)
                .ActiveChallengeId.Should().Be(danubeQuiz.Id);
        }
        for (var answered = 0; answered < danubeQuiz.Questions.Count; answered++)
        {
            var play = await client.GetFromJsonAsync<QuizPlayDto>($"/api/games/quizzes/{danubeQuiz.Id}/play", JsonOptions);
            var answer = await client.PostAsJsonAsync($"/api/games/quizzes/{danubeQuiz.Id}/answers",
                new SubmitAnswerDto(play!.CurrentQuestion!.Id, 0));
            answer.StatusCode.Should().Be(HttpStatusCode.NoContent);
        }

        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.ThematicChallengeParticipations.Single(participation =>
            participation.ExplorerId == WellKnownUsers.NinthExplorer && participation.ThematicChallengeId == hungary.Id);
        stored.ActiveChallengeId.Should().BeNull();
        stored.SolvedChallengeIds.Should().Equal(danubeQuiz.Id);
        assertContext.QuizParticipations.Single(participation =>
            participation.ExplorerId == WellKnownUsers.NinthExplorer && participation.QuizId == danubeQuiz.Id)
            .SolvedAt.Should().NotBeNull();
    }
}
