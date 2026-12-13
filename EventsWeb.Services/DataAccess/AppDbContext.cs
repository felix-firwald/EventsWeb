using EventsWeb.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace EventsWeb.Services.DataAccess
{
    internal sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
    {
        public DbSet<Event> Events => this.Set<Event>();
        public DbSet<Booking> Bookings => this.Set<Booking>();

        public IQueryable<Event> ActiveEvents => this.Events.Where(entity => !entity.IsDeleted);

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        }
    }
}
