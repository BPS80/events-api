namespace EventsApi.Models;

public class Booking
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public required Guid EventId { get; init; }

    public BookingStatus Status { get; set; } = BookingStatus.Pending;

    public DateTime CreatedAt { get; init; } = DateTime.UtcNow;

    public DateTime? ProcessedAt { get; set; }
}
