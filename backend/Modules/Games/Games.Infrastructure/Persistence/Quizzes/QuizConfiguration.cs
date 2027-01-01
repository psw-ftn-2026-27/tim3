using Games.Domain.Quizzes;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Games.Infrastructure.Persistence.Quizzes;

internal static class QuizConfiguration
{
    public static void ConfigureQuizzes(this ModelBuilder modelBuilder)
    {
        ConfigureQuiz(modelBuilder.Entity<Quiz>());
        ConfigureQuestion(modelBuilder.Entity<Question>());
    }

    private static void ConfigureQuiz(EntityTypeBuilder<Quiz> builder)
    {
        builder.Property(quiz => quiz.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property<long>("_revision").HasColumnName("Revision").IsConcurrencyToken();

        // The details keep the columns they had before they were grouped into a value object.
        builder.OwnsOne(quiz => quiz.Details, details =>
        {
            details.Property(value => value.Title).HasColumnName("Title").HasMaxLength(200);
            details.Property(value => value.Description).HasColumnName("Description");
            details.Property(value => value.ExperiencePoints).HasColumnName("ExperiencePoints");
        });

        builder.OwnsOne(quiz => quiz.Location);
        builder.OwnsOne(quiz => quiz.ChainMembership, membership =>
        {
            membership.Property(value => value.Kind).HasConversion<string>().HasMaxLength(20);
        });

        builder.HasMany(quiz => quiz.Questions)
            .WithOne()
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(quiz => quiz.Questions).AutoInclude();
    }

    private static void ConfigureQuestion(EntityTypeBuilder<Question> builder)
    {
        builder.ToTable("Questions");
        builder.Property(question => question.Id).ValueGeneratedNever();

        builder.OwnsMany(question => question.Answers, answers =>
        {
            answers.ToJson();
        });
    }
}
