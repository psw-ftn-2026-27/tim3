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
        // The details keep the columns they had before they were grouped into a value object.
        builder.OwnsOne(entry => entry.Details, details =>
        {
            details.Property(value => value.Title).HasColumnName("Title").HasMaxLength(200);
            details.Property(value => value.OutingDate).HasColumnName("OutingDate");
            details.Property(value => value.Place).HasColumnName("Place").HasMaxLength(200);
            details.Property(value => value.Description).HasColumnName("Description");
            details.PrimitiveCollection(value => value.Images).HasColumnName("Images");
            details.PrimitiveCollection(value => value.ParticipantIds).HasColumnName("ParticipantIds");
        });
    }
}
