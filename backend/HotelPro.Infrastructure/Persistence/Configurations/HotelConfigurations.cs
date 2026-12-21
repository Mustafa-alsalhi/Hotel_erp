using HotelPro.Domain.Entities.Hotel;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HotelPro.Infrastructure.Persistence.Configurations;

public class HotelSettingsConfiguration : IEntityTypeConfiguration<HotelSettings>
{
    public void Configure(EntityTypeBuilder<HotelSettings> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.HotelName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.CurrencyCode).HasMaxLength(10).IsRequired();
        builder.Property(x => x.CurrencySymbol).HasMaxLength(10).IsRequired();
        builder.Property(x => x.TaxRatePercentage).HasPrecision(5, 2);
        builder.Property(x => x.InvoicePrefix).HasMaxLength(20).IsRequired();
        builder.Property(x => x.ReservationPrefix).HasMaxLength(20).IsRequired();
    }
}

public class RoomTypeConfiguration : IEntityTypeConfiguration<RoomType>
{
    public void Configure(EntityTypeBuilder<RoomType> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Code).HasMaxLength(30).IsRequired();
        builder.Property(x => x.BasePricePerNight).HasPrecision(18, 2);
        builder.Property(x => x.AreaSqm).HasPrecision(10, 2);
        builder.HasIndex(x => x.Code).IsUnique();
    }
}

public class RoomConfiguration : IEntityTypeConfiguration<Room>
{
    public void Configure(EntityTypeBuilder<Room> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.RoomNumber).HasMaxLength(20).IsRequired();
        builder.Property(x => x.BasePrice).HasPrecision(18, 2);
        builder.Property(x => x.RowVersion).IsRowVersion();
        builder.HasIndex(x => x.RoomNumber).IsUnique();
        builder.HasIndex(x => new { x.Floor, x.Status });

        builder.HasOne(x => x.RoomType)
            .WithMany(rt => rt.Rooms)
            .HasForeignKey(x => x.RoomTypeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class RoomAmenityConfiguration : IEntityTypeConfiguration<RoomAmenity>
{
    public void Configure(EntityTypeBuilder<RoomAmenity> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).HasMaxLength(100).IsRequired();
        builder.HasOne(x => x.Room)
            .WithMany(r => r.Amenities)
            .HasForeignKey(x => x.RoomId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class GuestConfiguration : IEntityTypeConfiguration<Guest>
{
    public void Configure(EntityTypeBuilder<Guest> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.FirstName).HasMaxLength(100).IsRequired();
        builder.Property(x => x.LastName).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Email).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Phone).HasMaxLength(40).IsRequired();
        builder.Property(x => x.NationalIdOrPassport).HasMaxLength(80);
        builder.HasIndex(x => x.Email);
        builder.HasIndex(x => x.Phone);
        builder.HasIndex(x => x.NationalIdOrPassport);
    }
}

public class GuestDocumentConfiguration : IEntityTypeConfiguration<GuestDocument>
{
    public void Configure(EntityTypeBuilder<GuestDocument> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.DocumentType).HasMaxLength(60).IsRequired();
        builder.Property(x => x.DocumentNumber).HasMaxLength(100).IsRequired();
        builder.HasOne(x => x.Guest)
            .WithMany(g => g.Documents)
            .HasForeignKey(x => x.GuestId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
