using EventsWeb.Core.Entities;
using EventsWeb.Core.Enums;
using EventsWeb.Core.Exceptions;
using EventsWeb.Core.Interface;
using EventsWeb.Services.DataAccess;
using Microsoft.EntityFrameworkCore;

namespace EventsWeb.Services.Services
{
    internal sealed class BookingService(AppDbContext context) : IBookingService
    {
        private static readonly SemaphoreSlim SeatChanges = new(1, 1);

        public async Task<Booking> CreateBookingAsync(Guid eventId)
        {
            await SeatChanges.WaitAsync();
            try
            {
                Event entity = await context.ActiveEvents.SingleOrDefaultAsync(entity => entity.Id == eventId) ?? throw new NotFoundException();
                while (!entity.IsDeleted)
                {
                    if (!entity.TryReserveSeats())
                    {
                        throw new NoAvailableSeatsException("No available seats for this event");
                    }
                    Booking booking = Booking.Create(eventId);
                    context.Bookings.Add(booking);
                    try
                    {
                        await context.SaveChangesAsync();
                        return booking;
                    }
                    catch (DbUpdateConcurrencyException)
                    {
                        context.Entry(booking).State = EntityState.Detached;
                        await context.Entry(entity).ReloadAsync();
                    }
                }
                throw new NotFoundException();
            }
            finally
            {
                SeatChanges.Release();
            }
        }

        public async Task<Booking> GetBookingByIdAsync(Guid bookingId)
        {
            return await context.Bookings.AsNoTracking().SingleOrDefaultAsync(booking => booking.Id == bookingId) ?? throw new NotFoundException();
        }

        public async Task ConfirmAsync(Guid bookingId, CancellationToken cancellationToken = default)
        {
            Booking booking = await this.GetTrackedBookingAsync(bookingId, cancellationToken);
            if (booking.Status != BookingStatus.Pending)
            {
                return;
            }

            bool eventExists = await context.ActiveEvents.AnyAsync(entity => entity.Id == booking.EventId, cancellationToken);
            if (eventExists)
            {
                booking.Confirm();
            }
            else
            {
                booking.Reject();
            }

            try
            {
                await context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                await context.Entry(booking).ReloadAsync(cancellationToken);
            }
        }

        public async Task RejectAsync(Guid bookingId, CancellationToken cancellationToken = default)
        {
            await SeatChanges.WaitAsync(cancellationToken);
            try
            {
                Booking booking = await this.GetTrackedBookingAsync(bookingId, cancellationToken);
                while (booking.Status == BookingStatus.Pending)
                {
                    Event? entity = await context.ActiveEvents.SingleOrDefaultAsync(entity => entity.Id == booking.EventId, cancellationToken);
                    booking.Reject();
                    entity?.ReleaseSeats();
                    try
                    {
                        await context.SaveChangesAsync(cancellationToken);
                        return;
                    }
                    catch (DbUpdateConcurrencyException)
                    {
                        await context.Entry(booking).ReloadAsync(cancellationToken);
                        if (entity is not null)
                        {
                            await context.Entry(entity).ReloadAsync(cancellationToken);
                        }
                    }
                }
            }
            finally
            {
                SeatChanges.Release();
            }
        }

        private async Task<Booking> GetTrackedBookingAsync(Guid bookingId, CancellationToken cancellationToken)
        {
            return await context.Bookings.SingleOrDefaultAsync(booking => booking.Id == bookingId, cancellationToken) ?? throw new NotFoundException();
        }
    }
}
