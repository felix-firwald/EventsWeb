using EventsWeb.Core.DTO;
using EventsWeb.Core.Entities;
using EventsWeb.Core.Exceptions;

namespace EventsWeb.Core.Interface
{
    /// <summary>
    /// Service working with <see cref="Event"/> entities
    /// </summary>
    public interface IEventService
    {
        /// <summary>
        /// Get all events
        /// </summary>
        public Task<PaginatedResult<Event>> GetEventsAsync(PaginationRequestDto pagination, string? title = null, DateTime? from = null, DateTime? to = null);

        /// <summary>
        /// Gets an event by its id if exists, otherwise throws <see cref="NotFoundException"/>
        /// </summary>
        public Task<Event> GetByIdAsync(Guid id);

        /// <summary>
        /// Creates new event
        /// </summary>
        public Task<Event> CreateAsync(CreateEventDto dto);

        /// <summary>
        /// Updates existing event
        /// </summary>
        public Task UpdateAsync(Guid id, CreateEventDto dto);

        /// <summary>
        /// Deletes existing event
        /// </summary>
        public Task DeleteAsync(Guid id);
    }
}
