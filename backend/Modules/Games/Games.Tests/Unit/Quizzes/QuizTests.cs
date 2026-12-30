using FluentAssertions;
using Games.Domain.Chains;
using Games.Domain.Locations;
using Games.Domain.Quizzes;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Unit.Quizzes;

public class QuizTests
{
    private static Quiz CreateQuiz() =>
        new(WellKnownUsers.Administrator, new QuizDetails("Petrovaradinska tvrđava", "Pitanja o tvrđavi.", 50));

    private static Quiz CreateQuizWithQuestion()
    {
        var quiz = CreateQuiz();
        quiz.AddQuestion("Koliko je stara Sahat kula?", [new Answer("Oko 300 godina", true), new Answer("Oko 50 godina", false)]);
        return quiz;
    }

    private static Quiz CreateQuizWithThreeQuestionsWithoutLocation(string description)
    {
        var quiz = new Quiz(WellKnownUsers.Administrator, new QuizDetails("Petrovaradinska tvrđava", description, 50));
        quiz.AddQuestion("Koliko je stara Sahat kula?", [new Answer("Oko 300 godina", true), new Answer("Oko 50 godina", false)]);
        quiz.AddQuestion("Na kojoj reci je tvrđava?", [new Answer("Dunav", true), new Answer("Sava", false)]);
        quiz.AddQuestion("Kako se zove tvrđavski festival?", [new Answer("Exit", true), new Answer("Zmajevi", false)]);
        return quiz;
    }

    private static Quiz CreateQuizWithThreeQuestions(string description)
    {
        var quiz = CreateQuizWithThreeQuestionsWithoutLocation(description);
        quiz.UpdateDetails(new QuizDetails("Petrovaradinska tvrđava", description, 50), new Location(45.2517, 19.8616));
        return quiz;
    }

    private static Quiz CreatePublishedQuiz()
    {
        var quiz = CreateQuizWithThreeQuestions("Pitanja o tvrđavi.");
        quiz.Publish();
        return quiz;
    }

    private static Quiz CreateRetiredQuiz()
    {
        var quiz = CreatePublishedQuiz();
        quiz.Retire();
        return quiz;
    }

    private static Quiz CreateArchivedQuiz()
    {
        var quiz = CreateRetiredQuiz();
        quiz.Archive();
        return quiz;
    }

    private static Quiz CreateQuizIn(QuizStatus status) => status switch
    {
        QuizStatus.Draft => CreateQuizWithThreeQuestions("Pitanja o tvrđavi."),
        QuizStatus.Published => CreatePublishedQuiz(),
        QuizStatus.Retired => CreateRetiredQuiz(),
        QuizStatus.Archived => CreateArchivedQuiz(),
        _ => throw new ArgumentOutOfRangeException(nameof(status))
    };

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Added_question_requires_text(string text)
    {
        var quiz = CreateQuiz();

        var addition = () => quiz.AddQuestion(text, [new Answer("Prvi", true), new Answer("Drugi", false)]);

        addition.Should().Throw<DomainException>();
        quiz.Questions.Should().BeEmpty();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Edited_question_requires_text(string text)
    {
        var quiz = CreateQuizWithQuestion();
        var questionId = quiz.Questions.Single().Id;

        var update = () => quiz.UpdateQuestion(questionId, text, [new Answer("Prvi", true), new Answer("Drugi", false)]);

        update.Should().Throw<DomainException>();
        quiz.Questions.Single().Text.Should().Be("Koliko je stara Sahat kula?");
    }

    [Fact]
    public void Question_with_more_than_four_answers_is_rejected()
    {
        var quiz = CreateQuiz();
        List<Answer> answers =
        [
            new("Prvi", true),
            new("Drugi", false),
            new("Treći", false),
            new("Četvrti", false),
            new("Peti", false)
        ];

        var addition = () => quiz.AddQuestion("Koji je tačan?", answers);

        addition.Should().Throw<DomainException>();
    }

    [Fact]
    public void Question_with_fewer_than_two_answers_is_rejected()
    {
        var quiz = CreateQuiz();

        var addition = () => quiz.AddQuestion("Koji je tačan?", [new Answer("Jedini", true)]);

        addition.Should().Throw<DomainException>();
        quiz.Questions.Should().BeEmpty();
    }

    [Fact]
    public void Added_question_without_a_correct_answer_is_rejected()
    {
        var quiz = CreateQuiz();

        var addition = () => quiz.AddQuestion("Koji je tačan?", [new Answer("Prvi", false), new Answer("Drugi", false)]);

        addition.Should().Throw<DomainException>();
        quiz.Questions.Should().BeEmpty();
    }

    [Fact]
    public void Edited_question_without_a_correct_answer_is_rejected()
    {
        var quiz = CreateQuizWithQuestion();
        var questionId = quiz.Questions.Single().Id;

        var update = () => quiz.UpdateQuestion(questionId, "Koji je tačan?", [new Answer("Prvi", false), new Answer("Drugi", false)]);

        update.Should().Throw<DomainException>();
        quiz.Questions.Single().Answers.Should().Contain(answer => answer.IsCorrect);
    }

    [Fact]
    public void Added_question_with_two_correct_answers_is_rejected()
    {
        var quiz = CreateQuiz();

        var addition = () => quiz.AddQuestion("Koji je tačan?", [new Answer("Prvi", true), new Answer("Drugi", true)]);

        addition.Should().Throw<DomainException>();
    }

    [Fact]
    public void Edited_question_with_two_correct_answers_is_rejected()
    {
        var quiz = CreateQuizWithQuestion();
        var questionId = quiz.Questions.Single().Id;

        var update = () => quiz.UpdateQuestion(questionId, "Koji je tačan?", [new Answer("Prvi", true), new Answer("Drugi", true)]);

        update.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Answer_requires_text(string text)
    {
        var quiz = CreateQuiz();

        var addition = () => quiz.AddQuestion("Koji je tačan?", [new Answer(text, true), new Answer("Drugi", false)]);

        addition.Should().Throw<DomainException>();
    }

    [Fact]
    public void Quiz_with_three_questions_and_instructions_is_published()
    {
        var quiz = CreateQuizWithThreeQuestions("Pitanja o tvrđavi.");

        quiz.Publish();

        quiz.Status.Should().Be(QuizStatus.Published);
    }

    [Fact]
    public void Quiz_in_a_thematic_challenge_is_not_published_on_its_own()
    {
        var quiz = new Quiz(WellKnownUsers.Administrator, new QuizDetails("Petrovaradinska tvrđava", "Pitanja o tvrđavi.", 50), new ChainMembership(ChainKind.ThematicChallenge, Guid.NewGuid()));
        quiz.AddQuestion("Koliko je stara Sahat kula?", [new Answer("Oko 300 godina", true), new Answer("Oko 50 godina", false)]);
        quiz.AddQuestion("Na kojoj reci je tvrđava?", [new Answer("Dunav", true), new Answer("Sava", false)]);
        quiz.AddQuestion("Kako se zove tvrđavski festival?", [new Answer("Exit", true), new Answer("Zmajevi", false)]);
        quiz.UpdateDetails(new QuizDetails("Petrovaradinska tvrđava", "Pitanja o tvrđavi.", 50), new Location(45.2517, 19.8616));

        var publishing = () => quiz.Publish();

        publishing.Should().Throw<DomainException>();
        quiz.Status.Should().Be(QuizStatus.Draft);
    }

    [Fact]
    public void Quiz_with_two_questions_is_not_published()
    {
        var quiz = CreateQuizWithThreeQuestions("Pitanja o tvrđavi.");
        quiz.RemoveQuestion(quiz.Questions[0].Id);

        var publication = () => quiz.Publish();

        publication.Should().Throw<DomainException>();
        quiz.Status.Should().Be(QuizStatus.Draft);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Quiz_without_instructions_is_not_published(string description)
    {
        var quiz = CreateQuizWithThreeQuestions(description);

        var publication = () => quiz.Publish();

        publication.Should().Throw<DomainException>();
        quiz.Status.Should().Be(QuizStatus.Draft);
    }

    [Fact]
    public void Quiz_without_a_location_is_not_published()
    {
        var quiz = CreateQuizWithThreeQuestionsWithoutLocation("Pitanja o tvrđavi.");

        var publication = () => quiz.Publish();

        publication.Should().Throw<DomainException>();
        quiz.Status.Should().Be(QuizStatus.Draft);
    }

    [Fact]
    public void Published_quiz_cannot_be_published_again()
    {
        var quiz = CreatePublishedQuiz();

        var publication = () => quiz.Publish();

        publication.Should().Throw<DomainException>();
    }

    [Fact]
    public void Details_of_a_published_quiz_cannot_be_changed()
    {
        var quiz = CreatePublishedQuiz();

        var update = () => quiz.UpdateDetails(new QuizDetails("Nov naziv", "Nov opis.", 40), null);

        update.Should().Throw<DomainException>();
        quiz.Details.Title.Should().Be("Petrovaradinska tvrđava");
    }

    [Fact]
    public void Question_cannot_be_added_to_a_published_quiz()
    {
        var quiz = CreatePublishedQuiz();

        var addition = () => quiz.AddQuestion("Novo pitanje?", [new Answer("Da", true), new Answer("Ne", false)]);

        addition.Should().Throw<DomainException>();
        quiz.Questions.Should().HaveCount(3);
    }

    [Fact]
    public void Question_of_a_published_quiz_cannot_be_edited()
    {
        var quiz = CreatePublishedQuiz();
        var question = quiz.Questions[0];

        var update = () => quiz.UpdateQuestion(question.Id, "Izmenjeno pitanje?", [new Answer("Da", true), new Answer("Ne", false)]);

        update.Should().Throw<DomainException>();
        question.Text.Should().Be("Koliko je stara Sahat kula?");
    }

    [Fact]
    public void Question_cannot_be_removed_from_a_published_quiz()
    {
        var quiz = CreatePublishedQuiz();
        var questionId = quiz.Questions[0].Id;

        var removal = () => quiz.RemoveQuestion(questionId);

        removal.Should().Throw<DomainException>();
        quiz.Questions.Should().Contain(question => question.Id == questionId);
    }

    [Fact]
    public void Published_quiz_is_retired()
    {
        var quiz = CreatePublishedQuiz();

        quiz.Retire();

        quiz.Status.Should().Be(QuizStatus.Retired);
    }

    [Theory]
    [InlineData(QuizStatus.Draft)]
    [InlineData(QuizStatus.Retired)]
    [InlineData(QuizStatus.Archived)]
    public void Quiz_that_is_not_published_cannot_be_retired(QuizStatus status)
    {
        var quiz = CreateQuizIn(status);

        var retirement = () => quiz.Retire();

        retirement.Should().Throw<DomainException>();
        quiz.Status.Should().Be(status);
    }

    [Fact]
    public void Retired_quiz_is_archived()
    {
        var quiz = CreateRetiredQuiz();

        quiz.Archive();

        quiz.Status.Should().Be(QuizStatus.Archived);
    }

    [Theory]
    [InlineData(QuizStatus.Draft)]
    [InlineData(QuizStatus.Published)]
    [InlineData(QuizStatus.Archived)]
    public void Quiz_that_is_not_retired_cannot_be_archived(QuizStatus status)
    {
        var quiz = CreateQuizIn(status);

        var archiving = () => quiz.Archive();

        archiving.Should().Throw<DomainException>();
        quiz.Status.Should().Be(status);
    }

    [Fact]
    public void Retired_quiz_is_published_again()
    {
        var quiz = CreateRetiredQuiz();

        quiz.Publish();

        quiz.Status.Should().Be(QuizStatus.Published);
    }

    [Fact]
    public void Archived_quiz_cannot_be_published()
    {
        var quiz = CreateArchivedQuiz();

        var publication = () => quiz.Publish();

        publication.Should().Throw<DomainException>();
        quiz.Status.Should().Be(QuizStatus.Archived);
    }

    [Theory]
    [InlineData(QuizStatus.Draft)]
    [InlineData(QuizStatus.Archived)]
    public void Draft_or_archived_quiz_can_be_deleted(QuizStatus status)
    {
        var quiz = CreateQuizIn(status);

        var deletion = () => quiz.EnsureCanBeDeleted();

        deletion.Should().NotThrow();
    }

    [Theory]
    [InlineData(QuizStatus.Published)]
    [InlineData(QuizStatus.Retired)]
    public void Published_or_retired_quiz_cannot_be_deleted(QuizStatus status)
    {
        var quiz = CreateQuizIn(status);

        var deletion = () => quiz.EnsureCanBeDeleted();

        deletion.Should().Throw<DomainException>();
    }

    [Fact]
    public void Quiz_in_a_chain_cannot_be_used_for_conquest()
    {
        var details = new QuizDetails("Petrovaradinska tvrđava", "Pitanja o tvrđavi.", 50);
        var quiz = new Quiz(WellKnownUsers.Administrator, details, new ChainMembership(ChainKind.ThematicChallenge, Guid.NewGuid()));
        quiz.UpdateDetails(details, new Location(45.2517, 19.8616));

        var use = () => quiz.UseForConquest();

        use.Should().Throw<DomainException>();
        quiz.IsForConquest.Should().BeFalse();
    }

    [Fact]
    public void Quiz_without_a_location_cannot_be_used_for_conquest()
    {
        var quiz = CreateQuiz();

        var use = () => quiz.UseForConquest();

        use.Should().Throw<DomainException>();
        quiz.IsForConquest.Should().BeFalse();
    }

    [Fact]
    public void Archived_quiz_cannot_be_used_for_conquest()
    {
        var quiz = CreateArchivedQuiz();

        var use = () => quiz.UseForConquest();

        use.Should().Throw<DomainException>();
        quiz.IsForConquest.Should().BeFalse();
    }

    [Theory]
    [InlineData(QuizStatus.Draft)]
    [InlineData(QuizStatus.Published)]
    [InlineData(QuizStatus.Retired)]
    public void Draft_published_or_retired_quiz_with_a_location_can_be_used_for_conquest(QuizStatus status)
    {
        var quiz = CreateQuizIn(status);

        quiz.UseForConquest();

        quiz.IsForConquest.Should().BeTrue();
    }

    [Fact]
    public void Location_of_a_quiz_used_for_conquest_cannot_be_removed()
    {
        var quiz = CreateQuizIn(QuizStatus.Draft);
        quiz.UseForConquest();

        var update = () => quiz.UpdateDetails(new QuizDetails("Sahat kula", "Pitanja o kuli.", 50), null);

        update.Should().Throw<DomainException>();
        quiz.Location.Should().NotBeNull();
        quiz.Details.Title.Should().Be("Petrovaradinska tvrđava");
    }

    [Fact]
    public void Archiving_a_quiz_removes_it_from_conquest()
    {
        var quiz = CreateRetiredQuiz();
        quiz.UseForConquest();

        quiz.Archive();

        quiz.IsForConquest.Should().BeFalse();
    }

    [Fact]
    public void Published_quiz_can_be_removed_from_conquest()
    {
        var quiz = CreatePublishedQuiz();
        quiz.UseForConquest();

        quiz.RemoveFromConquest();

        quiz.IsForConquest.Should().BeFalse();
    }

    [Fact]
    public void Quiz_in_a_competition_cannot_award_experience_of_its_own()
    {
        var competition = new ChainMembership(ChainKind.Competition, Guid.NewGuid());

        var creation = () => new Quiz(WellKnownUsers.Administrator, new QuizDetails("Petrovaradinska tvrđava", "", 50), competition);

        creation.Should().Throw<DomainException>();
    }

    [Fact]
    public void Quiz_outside_a_competition_must_award_experience()
    {
        var creation = () => new Quiz(WellKnownUsers.Administrator, new QuizDetails("Petrovaradinska tvrđava", "", 0));

        creation.Should().Throw<DomainException>();
    }
}
