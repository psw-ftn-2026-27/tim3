using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Social.Domain.Outings;

namespace Social.Infrastructure.Persistence.Outings;

internal static class OutingConfiguration
{
    public static void ConfigureOutings(this ModelBuilder modelBuilder)
    {
        ConfigureOuting(modelBuilder.Entity<Outing>());
    }

    private static void ConfigureOuting(EntityTypeBuilder<Outing> builder)
    {
        builder.OwnsOne(outing => outing.Details, details =>
        {
            details.Property(value => value.Title).HasColumnName("Title").HasMaxLength(200);
            details.Property(value => value.DepartureDate).HasColumnName("DepartureDate");
            details.Property(value => value.MeetingPlace).HasColumnName("MeetingPlace").HasMaxLength(200);
            details.Property(value => value.GatheringTime).HasColumnName("GatheringTime");
            details.Property(value => value.WhatToBring).HasColumnName("WhatToBring");
            details.Property(value => value.Destination).HasColumnName("Destination").HasMaxLength(200);
        });
        builder.Navigation(outing => outing.Details).IsRequired();

        // The parcels never change after scheduling and are always read with the outing.
        builder.OwnsMany(outing => outing.Parcels, parcels =>
        {
            parcels.ToJson();
            parcels.OwnsOne(parcel => parcel.Puzzle, puzzle =>
            {
                puzzle.Property(value => value.Kind).HasConversion<string>();
            });
        });
    }
}
