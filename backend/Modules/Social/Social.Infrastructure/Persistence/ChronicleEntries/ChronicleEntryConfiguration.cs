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
        // P10 of the outing wrap-up: at most one entry is recorded from an outing, even when two moderators
        // save at the same time. Entries recorded by hand have no outing, and PostgreSQL lets many rows be null.
        builder.HasIndex(entry => entry.OutingId).IsUnique();

        // The details keep the columns they had before they were grouped into a value object.
        builder.OwnsOne(entry => entry.Details, details =>
        {
            details.Property(value => value.Title).HasColumnName("Title").HasMaxLength(200);
            details.Property(value => value.OutingDate).HasColumnName("OutingDate");
            details.Property(value => value.Place).HasColumnName("Place").HasMaxLength(200);
            details.Property(value => value.Description).HasColumnName("Description");
            details.PrimitiveCollection(value => value.Images).HasColumnName("Images");
            details.PrimitiveCollection(value => value.ParticipantIds).HasColumnName("ParticipantIds");
            // The kind and the placement are a value inside the details and keep their own columns.
            details.OwnsOne(value => value.KindAndPlacement, kindAndPlacement =>
            {
                // Entries that existed before kinds were added are outings without a placement. The default
                // is only for those rows: EF always writes the kind, because it would otherwise skip Outing
                // (the enum's first value) and an edit could not turn a competition into an outing.
                kindAndPlacement.Property(value => value.Kind).HasColumnName("Kind").HasConversion<string>()
                    .HasMaxLength(20).HasDefaultValueSql("'Outing'").ValueGeneratedNever();
                kindAndPlacement.Property(value => value.Placement).HasColumnName("Placement")
                    .HasConversion<string>().HasMaxLength(20);
            });
            details.Navigation(value => value.KindAndPlacement).IsRequired();
        });
    }
}
