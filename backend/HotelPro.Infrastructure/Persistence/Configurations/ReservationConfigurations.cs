using HotelPro.Domain.Entities.Reservations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HotelPro.Infrastructure.Persistence.Configurations;

public class RatePlanConfiguration : IEntityTypeConfiguration<RatePlan>
{
    public void Configure(EntityTypeBuilder<RatePlan> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).HasMaxLength(120).IsRequired();
        builder.Property(x => x.Code).HasMaxLength(40).IsRequired();
        builder.Property(x => x.DiscountValue).HasPrecision(18, 2);
        builder.Property(x => x.WeekendMultiplier).HasPrecision(6, 4);
        builder.Property(x => x.LongStayDiscountPercentage).HasPrecision(5, 2);
        builder.HasIndex(x => x.Code).IsUnique();
    }
}

public class SeasonalRateConfiguration : IEntityTypeConfiguration<SeasonalRate>
{
    public void Configure(EntityTypeBuilder<SeasonalRate> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).HasMaxLength(120).IsRequired();
        builder.Property(x => x.Multiplier).HasPrecision(6, 4);
        builder.Property(x => x.FixedOverridePrice).HasPrecision(18, 2);
        builder.HasIndex(x => new { x.StartDate, x.EndDate });
        builder.HasOne(x => x.RoomType)
            .WithMany()
            .HasForeignKey(x => x.RoomTypeId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}

public class ReservationConfiguration : IEntityTypeConfiguration<Reservation>
{
    public void Configure(EntityTypeBuilder<Reservation> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.ReservationNumber).HasMaxLength(40).IsRequired();
        builder.Property(x => x.SubTotal).HasPrecision(18, 2);
        builder.Property(x => x.DiscountAmount).HasPrecision(18, 2);
        builder.Property(x => x.TaxAmount).HasPrecision(18, 2);
        builder.Property(x => x.TotalAmount).HasPrecision(18, 2);
        builder.Property(x => x.RowVersion).IsRowVersion();

        builder.HasIndex(x => x.ReservationNumber).IsUnique();
        builder.HasIndex(x => new { x.CheckInDate, x.CheckOutDate, x.Status });

        builder.HasOne(x => x.PrimaryGuest)
            .WithMany()
            .HasForeignKey(x => x.PrimaryGuestId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.RatePlan)
            .WithMany()
            .HasForeignKey(x => x.RatePlanId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}

public class ReservationRoomConfiguration : IEntityTypeConfiguration<ReservationRoom>
{
    public void Configure(EntityTypeBuilder<ReservationRoom> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.NightlyBasePrice).HasPrecision(18, 2);
        builder.Property(x => x.TotalRoomAmount).HasPrecision(18, 2);
        builder.HasIndex(x => new { x.ReservationId, x.RoomId }).IsUnique();

        builder.HasOne(x => x.Reservation)
            .WithMany(r => r.ReservationRooms)
            .HasForeignKey(x => x.ReservationId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Room)
            .WithMany()
            .HasForeignKey(x => x.RoomId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.RoomType)
            .WithMany()
            .HasForeignKey(x => x.RoomTypeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class ReservationGuestConfiguration : IEntityTypeConfiguration<ReservationGuest>
{
    public void Configure(EntityTypeBuilder<ReservationGuest> builder)
    {
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => new { x.ReservationId, x.GuestId }).IsUnique();

        builder.HasOne(x => x.Reservation)
            .WithMany(r => r.ReservationGuests)
            .HasForeignKey(x => x.ReservationId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Guest)
            .WithMany()
            .HasForeignKey(x => x.GuestId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class ReservationStatusHistoryConfiguration : IEntityTypeConfiguration<ReservationStatusHistory>
{
    public void Configure(EntityTypeBuilder<ReservationStatusHistory> builder)
    {
        builder.HasKey(x => x.Id);
        builder.HasOne(x => x.Reservation)
            .WithMany(r => r.StatusHistories)
            .HasForeignKey(x => x.ReservationId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class DailyReservationRateConfiguration : IEntityTypeConfiguration<DailyReservationRate>
{
    public void Configure(EntityTypeBuilder<DailyReservationRate> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.BaseRate).HasPrecision(18, 2);
        builder.Property(x => x.AppliedMultiplier).HasPrecision(6, 4);
        builder.Property(x => x.DiscountAmount).HasPrecision(18, 2);
        builder.Property(x => x.FinalNightlyRate).HasPrecision(18, 2);
        builder.HasIndex(x => new { x.ReservationId, x.RoomId, x.StayDate }).IsUnique();

        builder.HasOne(x => x.Reservation)
            .WithMany(r => r.DailyRates)
            .HasForeignKey(x => x.ReservationId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Room)
            .WithMany()
            .HasForeignKey(x => x.RoomId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
