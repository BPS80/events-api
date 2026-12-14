using EventsApi.Models;

namespace EventsApi.DataAccess;

public class InMemoryBookingStore
{
    private readonly Dictionary<Guid, Booking> _bookings = new();
    private readonly object _lock = new();

    public void Add(Booking booking)
    {
        lock (_lock)
        {
            _bookings.Add(booking.Id, Copy(booking));
        }
    }

    public Booking? GetById(Guid id)
    {
        lock (_lock)
        {
            return _bookings.TryGetValue(id, out var booking) ? Copy(booking) : null;
        }
    }

    public IReadOnlyList<Booking> GetPending()
    {
        lock (_lock)
        {
            return _bookings.Values
                .Where(booking => booking.Status == BookingStatus.Pending)
                .Select(Copy)
                .ToList();
        }
    }

    public bool TryComplete(Guid id, BookingStatus status, DateTime processedAt)
    {
        if (status is not (BookingStatus.Confirmed or BookingStatus.Rejected))
        {
            throw new ArgumentOutOfRangeException(nameof(status));
        }

        lock (_lock)
        {
            if (!_bookings.TryGetValue(id, out var booking) || booking.Status != BookingStatus.Pending)
            {
                return false;
            }

            booking.Status = status;
            booking.ProcessedAt = processedAt;
            return true;
        }
    }

    private static Booking Copy(Booking source)
    {
        return new Booking
        {
            Id = source.Id,
            EventId = source.EventId,
            Status = source.Status,
            CreatedAt = source.CreatedAt,
            ProcessedAt = source.ProcessedAt
        };
    }
}
