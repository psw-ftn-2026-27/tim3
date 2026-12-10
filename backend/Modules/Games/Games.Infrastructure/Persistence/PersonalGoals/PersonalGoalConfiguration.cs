using Games.Domain.PersonalGoals;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Games.Infrastructure.Persistence.PersonalGoals;

internal static class PersonalGoalConfiguration
{
    public static void ConfigurePersonalGoals(this ModelBuilder modelBuilder)
    {
        ConfigurePersonalGoal(modelBuilder.Entity<PersonalGoal>());
    }

    private static void ConfigurePersonalGoal(EntityTypeBuilder<PersonalGoal> builder)
    {
        builder.Property(personalGoal => personalGoal.Id).ValueGeneratedNever();
        builder.Property(personalGoal => personalGoal.Type).HasConversion<string>().HasMaxLength(20);
        builder.Property(personalGoal => personalGoal.ChallengeType).HasConversion<string>().HasMaxLength(20);
        builder.HasIndex(personalGoal => personalGoal.ExplorerId);
    }
}
