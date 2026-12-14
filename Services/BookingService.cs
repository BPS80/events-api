using EventsApi.DataAccess;
using EventsApi.DTOs;
using EventsApi.Models;

namespace EventsApi.Services;

public class BookingService(IEventService eventService, InMemoryBookingStore bookingStore) : IBookingService
{
    public Task<BookingInfo> CreateBookingAsync(Guid eventId)
    {
        if (eventService.GetById(eventId) is null)
        {
            return Task.FromException<BookingInfo>(
                new KeyNotFoundException($"Событие с идентификатором {eventId} не найдено."));
        }

        var booking = new Booking { EventId = eventId };
        bookingStore.Add(booking);

        return Task.FromResult(ToBookingInfo(booking));
    }

    public Task<BookingInfo?> GetBookingByIdAsync(Guid bookingId)
    {
        var booking = bookingStore.GetById(bookingId);

        return Task.FromResult(booking is null ? null : ToBookingInfo(booking));
    }

    private static BookingInfo ToBookingInfo(Booking booking)
    {
        return new BookingInfo(booking.Id, booking.EventId, booking.Status, booking.CreatedAt, booking.ProcessedAt);
    }
}
