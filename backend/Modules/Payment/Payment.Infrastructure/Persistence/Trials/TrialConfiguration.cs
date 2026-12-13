using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Payment.Domain.Trials;

namespace Payment.Infrastructure.Persistence.Trials;

internal static class TrialConfiguration
{
    public static void ConfigureTrials(this ModelBuilder modelBuilder)
    {
        ConfigureTrial(modelBuilder.Entity<Trial>());
    }

    private static void ConfigureTrial(EntityTypeBuilder<Trial> builder)
    {
        builder.Property(trial => trial.Id).ValueGeneratedNever();
        builder.HasIndex(trial => new { trial.BuyerId, trial.TourId }).IsUnique();
    }
}
