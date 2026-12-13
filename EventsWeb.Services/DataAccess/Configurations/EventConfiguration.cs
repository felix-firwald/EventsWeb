using EventsWeb.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EventsWeb.Services.DataAccess.Configurations
{
    internal sealed class EventConfiguration : IEntityTypeConfiguration<Event>
    {
        public void Configure(EntityTypeBuilder<Event> builder)
        {
            builder.ToTable("events");
            builder.HasKey(entity => entity.Id);
            builder.Property(entity => entity.Id).ValueGeneratedNever();
            builder.Property(entity => entity.Title).IsRequired().HasMaxLength(Event.MaxTitleLength);
            builder.Property(entity => entity.Description).HasMaxLength(Event.MaxDescriptionLength);
            builder.Property(entity => entity.AvailableSeats).IsConcurrencyToken();
            builder.Property(entity => entity.IsDeleted).IsConcurrencyToken();
        }
    }
}
