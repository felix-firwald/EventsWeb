using EventsWeb.Core.DTO;
using EventsWeb.Core.Entities;
using EventsWeb.Core.Exceptions;
using EventsWeb.Core.Interface;
using EventsWeb.Services.DataAccess;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace EventsWeb.Services.Services
{
    internal sealed class EventService(AppDbContext context) : IEventService
    {
        public async Task<Event> CreateAsync(CreateEventDto dto)
        {
            (DateTime startAt, DateTime endAt) = ValidateEvent(dto);
            if (dto.TotalSeats is null or <= 0)
            {
                throw new ValidationException("Количество мест должно быть больше нуля.");
            }

            Event entity = Event.Create(dto.Title, dto.Description, startAt, endAt, dto.TotalSeats.Value);
            context.Events.Add(entity);
            await context.SaveChangesAsync();
            return entity;
        }

        public async Task<Event> GetByIdAsync(Guid id)
        {
            return await context.ActiveEvents.AsNoTracking().SingleOrDefaultAsync(entity => entity.Id == id)
                ?? throw new NotFoundException();
        }

        public async Task<PaginatedResult<Event>> GetEventsAsync(
            PaginationRequestDto pagination, string? title = null, DateTime? from = null, DateTime? to = null)
        {
            IQueryable<Event> query = context.ActiveEvents.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(title))
            {
                string search = title.ToLowerInvariant();
                query = query.Where(entity => entity.Title.ToLower().Contains(search));
            }
            if (from.HasValue)
            {
                DateTime start = ToUtc(from.Value);
                query = query.Where(entity => entity.StartAt >= start);
            }
            if (to.HasValue)
            {
                DateTime end = ToUtc(to.Value);
                query = query.Where(entity => entity.EndAt <= end);
            }

            int totalCount = await query.CountAsync();
            Event[] events = await query
                .OrderBy(entity => entity.StartAt)
                .ThenBy(entity => entity.Id)
                .Skip(pagination.SkipCount)
                .Take(pagination.PageSize)
                .ToArrayAsync();

            return new PaginatedResult<Event>
            {
                TotalCount = totalCount,
                CurrentPageNumber = pagination.CurrentPage,
                CurrentPageSize = events.Length,
                Entities = events
            };
        }

        public async Task UpdateAsync(Guid id, CreateEventDto dto)
        {
            (DateTime startAt, DateTime endAt) = ValidateEvent(dto);
            await this.SaveEventChangeAsync(id, entity =>
            {
                entity.Title = dto.Title;
                entity.Description = dto.Description;
                entity.StartAt = startAt;
                entity.EndAt = endAt;
            });
        }

        public Task DeleteAsync(Guid id)
        {
            return this.SaveEventChangeAsync(id, entity => entity.MarkDeleted());
        }

        private async Task SaveEventChangeAsync(Guid id, Action<Event> applyChange)
        {
            Event entity = await context.ActiveEvents.SingleOrDefaultAsync(entity => entity.Id == id) ?? throw new NotFoundException();

            while (!entity.IsDeleted)
            {
                applyChange(entity);
                try
                {
                    await context.SaveChangesAsync();
                    return;
                }
                catch (DbUpdateConcurrencyException)
                {
                    await context.Entry(entity).ReloadAsync();
                }
            }

            throw new NotFoundException();
        }

        private static (DateTime StartAt, DateTime EndAt) ValidateEvent(CreateEventDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Title))
            {
                throw new ValidationException("Укажите название события.");
            }
            if (dto.Title.Length > Event.MaxTitleLength)
            {
                throw new ValidationException($"Название события должно содержать не более {Event.MaxTitleLength} символов.");
            }
            if (dto.Description?.Length > Event.MaxDescriptionLength)
            {
                throw new ValidationException($"Описание события должно содержать не более {Event.MaxDescriptionLength} символов.");
            }

            DateTime startAt = ToUtc(dto.StartAt);
            DateTime endAt = ToUtc(dto.EndAt);
            if (startAt >= endAt)
            {
                throw new ValidationException("Дата окончания события должна быть позже даты начала.");
            }

            return (startAt, endAt);
        }

        private static DateTime ToUtc(DateTime value)
        {
            return value.Kind == DateTimeKind.Local
                ? value.ToUniversalTime()
                : DateTime.SpecifyKind(value, DateTimeKind.Utc);
        }
    }
}
