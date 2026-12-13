using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace EventsWeb.Core.Entities
{
    public class Event
    {
        public const int MaxTitleLength = 200;
        public const int MaxDescriptionLength = 2000;

        private Event()
        {
        }

        /// <summary>
        /// Represents unique ID of event
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// Represents
        /// </summary>
        public string Title { get; set; } = null!;

        /// <summary>
        /// Represents
        /// </summary>
        public string? Description { get; set; }

        /// <summary>
        /// Represents start date and time of the event
        /// </summary>
        public DateTime StartAt { get; set; }

        /// <summary>
        /// Represents end date and time of the event
        /// </summary>
        public DateTime EndAt { get; set; }

        /// <summary>
        /// Represents total count of seats
        /// </summary>
        public int TotalSeats { get; set; }

        /// <summary>
        /// Represents current available seats for booking
        /// </summary>
        public int AvailableSeats { get; set; }

        [JsonIgnore]
        public ICollection<Booking> Bookings { get; } = new List<Booking>();

        [JsonIgnore]
        public bool IsDeleted { get; private set; }

        public void MarkDeleted()
        {
            this.IsDeleted = true;
        }

        /// <summary>
        /// Creates new event
        /// </summary>
        public static Event Create(string title, string? description, DateTime startAt, DateTime endAt, int totalSeats)
        {
            if (totalSeats <= 0)
            {
                throw new ValidationException("Количество сидений должно быть больше нуля!");
            }
            Event result = new();
            result.Id = Guid.NewGuid();
            result.Title = title;
            result.Description = description;
            result.StartAt = startAt;
            result.EndAt = endAt;
            result.TotalSeats = totalSeats;
            result.AvailableSeats = result.TotalSeats;
            return result;
        }

        /// <summary>
        /// Try to reserve seats (if they are available)
        /// <para/>If not, <see langword="false"/> will be returned
        /// </summary>
        public bool TryReserveSeats(int count = 1)
        {
            ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(count, 0, nameof(count));
            int result = this.AvailableSeats - count;
            if (result >= 0)
            {
                this.AvailableSeats = result;
                return true;
            }
            return false;
        }

        /// <summary>
        /// Try to release seats
        /// </summary>
        public bool ReleaseSeats(int count = 1)
        {
            ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(count, 0, nameof(count));
            int result = this.AvailableSeats + count;
            if (result <= this.TotalSeats)
            {
                this.AvailableSeats = result;
                return true;
            }
            return false;
        }
    }
}
