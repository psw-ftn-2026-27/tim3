using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Social.Domain.ChronicleEntries;

namespace Social.Infrastructure.Persistence.ChronicleEntries;

internal static class ChronicleEntryConfiguration
{
    public static void ConfigureChronicleEntries(this ModelBuilder modelBuilder)
    {
        ConfigureChronicleEntry(modelBuilder.Entity<ChronicleEntry>());
    }

    private static void ConfigureChronicleEntry(EntityTypeBuilder<ChronicleEntry> builder)
    {
        builder.Property(entry => entry.Title).HasMaxLength(200);
        builder.Property(entry => entry.Place).HasMaxLength(200);
    }
}
