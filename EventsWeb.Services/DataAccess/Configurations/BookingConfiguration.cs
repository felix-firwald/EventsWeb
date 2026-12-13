using EventsWeb.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EventsWeb.Services.DataAccess.Configurations
{
    internal sealed class BookingConfiguration : IEntityTypeConfiguration<Booking>
    {
        public void Configure(EntityTypeBuilder<Booking> builder)
        {
            builder.ToTable("bookings");
            builder.HasKey(booking => booking.Id);
            builder.Property(booking => booking.Id).ValueGeneratedNever();
            builder.Property(booking => booking.Status).HasConversion<string>().HasMaxLength(16).IsConcurrencyToken();
            builder.HasIndex(booking => booking.Status);

            builder.HasOne(booking => booking.Event)
                .WithMany(entity => entity.Bookings)
                .HasForeignKey(booking => booking.EventId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
