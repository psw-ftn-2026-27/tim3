using FluentAssertions;
using Games.Domain.Chains;
using Games.Domain.ExplorerExperiences;
using Games.Domain.Locations;
using Games.Domain.QuizParticipations;
using Games.Domain.Quizzes;
using Games.Domain.Races;
using Games.Domain.ThematicChallengeParticipations;
using Games.Domain.ThematicChallenges;
using Games.Tests.Unit.Races;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Unit.QuizParticipations;

public class QuizPlayTests
{
    private static readonly Location QuizLocation = new(45.2517, 19.8616);
    private static readonly DateTime Now = new(2026, 11, 1, 10, 0, 0, DateTimeKind.Utc);
    private const double MetresPerDegreeOfLatitude = 6_371_000 * Math.PI / 180;

    private readonly QuizPlay _quizPlay = new(new ThematicChallengePlay(), new CompetitionRace());

    private static Quiz CreateDraftQuiz()
    {
        var quiz = new Quiz(WellKnownUsers.Administrator, new QuizDetails("Petrovaradinska tvrđava", "Pitanja o tvrđavi.", 50));
        quiz.AddQuestion("Koliko je stara Sahat kula?", [new Answer("Oko 300 godina", true), new Answer("Oko 50 godina", false)]);
        quiz.AddQuestion("Na kojoj reci je tvrđava?", [new Answer("Dunav", true), new Answer("Sava", false)]);
        quiz.AddQuestion("Kako se zove tvrđavski festival?", [new Answer("Exit", true), new Answer("Zmajevi", false)]);
        quiz.UpdateDetails(new QuizDetails("Petrovaradinska tvrđava", "Pitanja o tvrđavi.", 50), QuizLocation);
        return quiz;
    }

    private static Quiz CreatePublishedQuiz()
    {
        var quiz = CreateDraftQuiz();
        quiz.Publish();
        return quiz;
    }

    // A position due north of the quiz, the given number of metres away.
    private static Location PositionNorthOfQuiz(double metres) =>
        new(QuizLocation.Latitude + metres / MetresPerDegreeOfLatitude, QuizLocation.Longitude);

    private static ExplorerExperience CreateExplorerExperience() => new(WellKnownUsers.Explorer, 0);

    private QuizParticipation CreateActivatedParticipation(Quiz quiz)
    {
        var participation = new QuizParticipation(quiz.Id, WellKnownUsers.Explorer);
        _quizPlay.Activate(quiz, participation, null, null, new Position(QuizLocation, Now), Now);
        return participation;
    }

    [Fact]
    public void Explorer_at_the_maximum_distance_starts_the_quiz()
    {
        var quiz = CreatePublishedQuiz();
        var participation = new QuizParticipation(quiz.Id, WellKnownUsers.Explorer);

        _quizPlay.Activate(quiz, participation, null, null, new Position(PositionNorthOfQuiz(QuizPlay.MaxActivationDistanceInMetres), Now), Now);

        participation.NextQuestionId().Should().Be(quiz.Questions[0].Id);
    }

    [Fact]
    public void Explorer_beyond_the_maximum_distance_cannot_start_the_quiz()
    {
        var quiz = CreatePublishedQuiz();
        var participation = new QuizParticipation(quiz.Id, WellKnownUsers.Explorer);

        var activation = () => _quizPlay.Activate(quiz, participation, null, null,
            new Position(PositionNorthOfQuiz(QuizPlay.MaxActivationDistanceInMetres + 0.1), Now), Now);

        activation.Should().Throw<DomainException>();
        participation.CurrentPass.Should().Be(0);
    }

    [Fact]
    public void Unpublished_quiz_cannot_be_started()
    {
        var quiz = CreateDraftQuiz();
        var participation = new QuizParticipation(quiz.Id, WellKnownUsers.Explorer);

        var activation = () => _quizPlay.Activate(quiz, participation, null, null, new Position(QuizLocation, Now), Now);

        activation.Should().Throw<DomainException>();
        participation.CurrentPass.Should().Be(0);
    }

    [Fact]
    public void Published_quiz_from_a_competition_cannot_be_started_outside_a_race()
    {
        var quiz = new Quiz(WellKnownUsers.Administrator, new QuizDetails("Petrovaradinska tvrđava", "Pitanja o tvrđavi.", 0), new ChainMembership(ChainKind.Competition, Guid.NewGuid()));
        quiz.AddQuestion("Koliko je stara Sahat kula?", [new Answer("Oko 300 godina", true), new Answer("Oko 50 godina", false)]);
        quiz.AddQuestion("Na kojoj reci je tvrđava?", [new Answer("Dunav", true), new Answer("Sava", false)]);
        quiz.AddQuestion("Kako se zove tvrđavski festival?", [new Answer("Exit", true), new Answer("Zmajevi", false)]);
        quiz.UpdateDetails(new QuizDetails("Petrovaradinska tvrđava", "Pitanja o tvrđavi.", 0), QuizLocation);
        quiz.PublishWithChain();
        var participation = new QuizParticipation(quiz.Id, WellKnownUsers.Explorer);

        var activation = () => _quizPlay.Activate(quiz, participation, null, null, new Position(QuizLocation, Now), Now);

        activation.Should().Throw<DomainException>();
        participation.CurrentPass.Should().Be(0);
    }

    [Fact]
    public void End_of_the_first_pass_solves_the_quiz_with_the_correct_share_of_experience_rounded_down()
    {
        var quiz = CreatePublishedQuiz();
        var participation = CreateActivatedParticipation(quiz);
        _quizPlay.Answer(quiz, participation, CreateExplorerExperience(), null, null, quiz.Questions[0].Id, 0, Now);
        _quizPlay.Answer(quiz, participation, CreateExplorerExperience(), null, null, quiz.Questions[1].Id, 1, Now);

        _quizPlay.Answer(quiz, participation, CreateExplorerExperience(), null, null, quiz.Questions[2].Id, 0, Now);

        participation.SolvedAt.Should().Be(Now);
        participation.ExperienceGained.Should().Be(33);
    }

    [Fact]
    public void Repeat_pass_records_answers_to_incorrect_questions_without_changing_experience_or_solve_time()
    {
        var quiz = CreatePublishedQuiz();
        var participation = CreateActivatedParticipation(quiz);
        _quizPlay.Answer(quiz, participation, CreateExplorerExperience(), null, null, quiz.Questions[0].Id, 0, Now);
        _quizPlay.Answer(quiz, participation, CreateExplorerExperience(), null, null, quiz.Questions[1].Id, 1, Now);
        _quizPlay.Answer(quiz, participation, CreateExplorerExperience(), null, null, quiz.Questions[2].Id, 1, Now);
        var later = Now.AddHours(1);
        _quizPlay.Activate(quiz, participation, null, null, new Position(QuizLocation, later), later);
        _quizPlay.Answer(quiz, participation, CreateExplorerExperience(), null, null, quiz.Questions[1].Id, 0, later);

        _quizPlay.Answer(quiz, participation, CreateExplorerExperience(), null, null, quiz.Questions[2].Id, 0, later);

        participation.Answers.Should().HaveCount(5);
        participation.NextQuestionId().Should().BeNull();
        participation.SolvedAt.Should().Be(Now);
        participation.ExperienceGained.Should().Be(16);
    }

    [Fact]
    public void Solved_quiz_increases_the_total_experience_by_the_experience_gained_in_the_quiz()
    {
        var quiz = CreatePublishedQuiz();
        var participation = CreateActivatedParticipation(quiz);
        var explorerExperience = new ExplorerExperience(WellKnownUsers.Explorer, 100);
        _quizPlay.Answer(quiz, participation, explorerExperience, null, null, quiz.Questions[0].Id, 0, Now);
        _quizPlay.Answer(quiz, participation, explorerExperience, null, null, quiz.Questions[1].Id, 1, Now);

        _quizPlay.Answer(quiz, participation, explorerExperience, null, null, quiz.Questions[2].Id, 0, Now);

        explorerExperience.TotalExperience.Should().Be(100 + participation.ExperienceGained);
    }

    [Fact]
    public void Answer_that_does_not_end_the_first_pass_leaves_the_total_experience_unchanged()
    {
        var quiz = CreatePublishedQuiz();
        var participation = CreateActivatedParticipation(quiz);
        var explorerExperience = new ExplorerExperience(WellKnownUsers.Explorer, 100);
        _quizPlay.Answer(quiz, participation, explorerExperience, null, null, quiz.Questions[0].Id, 0, Now);

        _quizPlay.Answer(quiz, participation, explorerExperience, null, null, quiz.Questions[1].Id, 0, Now);

        explorerExperience.TotalExperience.Should().Be(100);
    }

    [Fact]
    public void Quiz_from_a_chain_cannot_be_activated_while_another_challenge_in_its_chain_is_active()
    {
        var thematicChallenge = new ThematicChallenge("Nedelja u Novom Sadu", null, new Place(PlaceKind.City, "Novi Sad"), 500, null);
        thematicChallenge.Publish(Now.AddDays(-1));
        var quiz = new Quiz(WellKnownUsers.Administrator, new QuizDetails("Petrovaradinska tvrđava", "Pitanja o tvrđavi.", 50), new ChainMembership(ChainKind.ThematicChallenge, thematicChallenge.Id));
        quiz.AddQuestion("Koliko je stara Sahat kula?", [new Answer("Oko 300 godina", true), new Answer("Oko 50 godina", false)]);
        quiz.AddQuestion("Na kojoj reci je tvrđava?", [new Answer("Dunav", true), new Answer("Sava", false)]);
        quiz.AddQuestion("Kako se zove tvrđavski festival?", [new Answer("Exit", true), new Answer("Zmajevi", false)]);
        quiz.UpdateDetails(new QuizDetails("Petrovaradinska tvrđava", "Pitanja o tvrđavi.", 50), QuizLocation);
        quiz.PublishWithChain();
        var thematicParticipation = new ThematicChallengeParticipation(WellKnownUsers.Explorer, thematicChallenge.Id);
        thematicParticipation.Activate(Guid.NewGuid());
        var participation = new QuizParticipation(quiz.Id, WellKnownUsers.Explorer);

        var activation = () => _quizPlay.Activate(quiz, participation, new ThematicChallengeChain(thematicChallenge, thematicParticipation, []), null,
            new Position(QuizLocation, Now), Now);

        activation.Should().Throw<DomainException>();
        participation.CurrentPass.Should().Be(0);
    }

    [Fact]
    public void Quiz_from_a_chain_cannot_be_solved_once_its_thematic_challenge_has_expired()
    {
        var thematicChallenge = new ThematicChallenge("Nedelja u Novom Sadu", null, new Place(PlaceKind.City, "Novi Sad"), 500, null);
        thematicChallenge.Publish(Now.AddDays(-6));
        var quiz = new Quiz(WellKnownUsers.Administrator, new QuizDetails("Petrovaradinska tvrđava", "Pitanja o tvrđavi.", 50), new ChainMembership(ChainKind.ThematicChallenge, thematicChallenge.Id));
        quiz.AddQuestion("Koliko je stara Sahat kula?", [new Answer("Oko 300 godina", true), new Answer("Oko 50 godina", false)]);
        quiz.AddQuestion("Na kojoj reci je tvrđava?", [new Answer("Dunav", true), new Answer("Sava", false)]);
        quiz.AddQuestion("Kako se zove tvrđavski festival?", [new Answer("Exit", true), new Answer("Zmajevi", false)]);
        quiz.UpdateDetails(new QuizDetails("Petrovaradinska tvrđava", "Pitanja o tvrđavi.", 50), QuizLocation);
        quiz.PublishWithChain();
        var thematicParticipation = new ThematicChallengeParticipation(WellKnownUsers.Explorer, thematicChallenge.Id);
        thematicParticipation.Activate(quiz.Id);
        var participation = new QuizParticipation(quiz.Id, WellKnownUsers.Explorer);
        _quizPlay.Activate(quiz, participation, new ThematicChallengeChain(thematicChallenge, thematicParticipation, []), null, new Position(QuizLocation, Now), Now);
        var afterDeadline = thematicChallenge.Deadline()!.Value;

        var answer = () => _quizPlay.Answer(quiz, participation, CreateExplorerExperience(), new ThematicChallengeChain(thematicChallenge,
            thematicParticipation, [quiz.Id]), null, quiz.Questions[0].Id, 0, afterDeadline);

        answer.Should().Throw<DomainException>();
        participation.Answers.Should().BeEmpty();
    }

    private static Quiz CreateRaceQuiz()
    {
        var quiz = new Quiz(WellKnownUsers.Administrator, new QuizDetails("Petrovaradinska tvrđava", "Pitanja o tvrđavi.", 0), new ChainMembership(ChainKind.Competition, Guid.NewGuid()));
        quiz.AddQuestion("Koliko je stara Sahat kula?", [new Answer("Oko 300 godina", true), new Answer("Oko 50 godina", false)]);
        quiz.AddQuestion("Na kojoj reci je tvrđava?", [new Answer("Dunav", true), new Answer("Sava", false)]);
        quiz.AddQuestion("Kako se zove tvrđavski festival?", [new Answer("Exit", true), new Answer("Zmajevi", false)]);
        quiz.UpdateDetails(new QuizDetails("Petrovaradinska tvrđava", "Pitanja o tvrđavi.", 0), QuizLocation);
        quiz.PublishWithChain();
        return quiz;
    }

    private static CompetitionRun CreateRun(Quiz quiz)
    {
        var lobby = RaceExamples.IndividualLobby(Now, WellKnownUsers.Explorer, WellKnownUsers.SecondExplorer);
        return RaceExamples.RunOf(lobby, new Race(lobby, [quiz.Id, Guid.NewGuid()], Now), 500);
    }

    [Fact]
    public void Quiz_in_a_race_is_not_solved_by_a_pass_with_an_incorrect_answer()
    {
        var quiz = CreateRaceQuiz();
        var run = CreateRun(quiz);
        var participation = new QuizParticipation(quiz.Id, WellKnownUsers.Explorer, run.Lobby.Id);
        _quizPlay.Activate(quiz, participation, null, run.Race, new Position(QuizLocation, Now), Now);
        _quizPlay.Answer(quiz, participation, CreateExplorerExperience(), null, run, quiz.Questions[0].Id, 0, Now);
        _quizPlay.Answer(quiz, participation, CreateExplorerExperience(), null, run, quiz.Questions[1].Id, 1, Now);

        _quizPlay.Answer(quiz, participation, CreateExplorerExperience(), null, run, quiz.Questions[2].Id, 0, Now);

        participation.SolvedAt.Should().BeNull();
        run.Race.ParticipantOf(WellKnownUsers.Explorer)!.SolvedChallengeIds.Should().BeEmpty();
    }

    [Fact]
    public void Quiz_in_a_race_is_solved_once_the_incorrect_questions_are_answered_correctly_in_a_repeat_pass()
    {
        var quiz = CreateRaceQuiz();
        var run = CreateRun(quiz);
        var participation = new QuizParticipation(quiz.Id, WellKnownUsers.Explorer, run.Lobby.Id);
        _quizPlay.Activate(quiz, participation, null, run.Race, new Position(QuizLocation, Now), Now);
        _quizPlay.Answer(quiz, participation, CreateExplorerExperience(), null, run, quiz.Questions[0].Id, 0, Now);
        _quizPlay.Answer(quiz, participation, CreateExplorerExperience(), null, run, quiz.Questions[1].Id, 1, Now);
        _quizPlay.Answer(quiz, participation, CreateExplorerExperience(), null, run, quiz.Questions[2].Id, 0, Now);
        var later = Now.AddMinutes(1);
        _quizPlay.Activate(quiz, participation, null, run.Race, new Position(QuizLocation, later), later);

        _quizPlay.Answer(quiz, participation, CreateExplorerExperience(), null, run, quiz.Questions[1].Id, 0, later);

        participation.SolvedAt.Should().Be(later);
        run.Race.ParticipantOf(WellKnownUsers.Explorer)!.SolvedChallengeIds.Should().Equal(quiz.Id);
    }

    [Fact]
    public void Explorer_who_is_competing_cannot_start_a_quiz_outside_the_race()
    {
        var quiz = CreatePublishedQuiz();
        var race = CreateRun(quiz).Race;
        var participation = new QuizParticipation(quiz.Id, WellKnownUsers.Explorer);

        var activation = () => _quizPlay.Activate(quiz, participation, null, race, new Position(QuizLocation, Now), Now);

        activation.Should().Throw<DomainException>();
        participation.CurrentPass.Should().Be(0);
    }
}
