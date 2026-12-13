using EventsWeb.Core.DTO;
using EventsWeb.Core.Entities;
using EventsWeb.Core.Interface;
using Microsoft.AspNetCore.Mvc;

namespace EventsWeb.Api.Controllers
{
    [Route("events")]
    [ApiController]
    public sealed class EventsController : ControllerBase
    {
        private IEventService eventService { get; }
        private IBookingService bookingService { get; }
        public EventsController(IEventService service, IBookingService bookingService)
        {
            this.eventService = service;
            this.bookingService = bookingService;
        }
        [HttpGet]
        public async Task<ActionResult<PaginatedResult<Event>>> GetAll(
            [FromQuery] string? title = null,
            [FromQuery] DateTime? from = null,
            [FromQuery] DateTime? to = null,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10)
        {
            return this.Ok(await this.eventService.GetEventsAsync(new(page, pageSize), title, from, to));
        }

        [HttpGet("{id:guid}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<Event>> Get(Guid id)
        {
            Event found = await this.eventService.GetByIdAsync(id);
            return this.Ok(found);
        }

        [HttpPost]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<Event>> Post([FromBody] CreateEventDto dto)
        {
            Event created = await this.eventService.CreateAsync(dto);
            return this.CreatedAtAction(nameof(Get), new { id = created.Id }, created);
        }

        [HttpPut("{id:guid}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Put(Guid id, [FromBody] CreateEventDto dto)
        {
            await this.eventService.UpdateAsync(id, dto);
            return this.NoContent();
        }

        [HttpPost("{id:guid}/book")]
        [ProducesResponseType(StatusCodes.Status202Accepted)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<Booking>> CreateBooking([FromRoute] Guid id)
        {
            Booking b = await this.bookingService.CreateBookingAsync(id);
            return this.Accepted($"/bookings/{b.Id}", b);
        }

        [HttpDelete("{id:guid}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Delete(Guid id)
        {
            await this.eventService.DeleteAsync(id);
            return this.NoContent();
        }
    }
}
