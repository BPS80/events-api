using EventsApi.DataAccess;
using EventsApi.Models;
using EventsApi.Services;

namespace EventsApi.Tests;

public class BookingServiceTests
{
    private readonly EventService _events = new();
    private readonly InMemoryBookingStore _bookings = new();
    private readonly IBookingService _service;

    public BookingServiceTests()
    {
        _service = new BookingService(_events, _bookings);
    }

    [Fact]
    public async Task CreateBookingAsync_ForExistingEvent_ReturnsPendingBooking()
    {
        var eventId = CreateEvent().Id;
        var before = DateTime.UtcNow;

        var booking = await _service.CreateBookingAsync(eventId);

        Assert.NotEqual(Guid.Empty, booking.Id);
        Assert.Equal(eventId, booking.EventId);
        Assert.Equal(BookingStatus.Pending, booking.Status);
        Assert.Equal(DateTimeKind.Utc, booking.CreatedAt.Kind);
        Assert.InRange(booking.CreatedAt, before, DateTime.UtcNow);
        Assert.Null(booking.ProcessedAt);
    }

    [Fact]
    public async Task CreateBookingAsync_ForSameEvent_AssignsUniqueIds()
    {
        var eventId = CreateEvent().Id;

        var bookings = await Task.WhenAll(
            _service.CreateBookingAsync(eventId),
            _service.CreateBookingAsync(eventId),
            _service.CreateBookingAsync(eventId));

        Assert.Equal(bookings.Length, bookings.Select(booking => booking.Id).Distinct().Count());
    }

    [Fact]
    public async Task GetBookingByIdAsync_ForExistingBooking_ReturnsStoredInfo()
    {
        var created = await _service.CreateBookingAsync(CreateEvent().Id);

        var booking = await _service.GetBookingByIdAsync(created.Id);

        Assert.Equal(created, booking);
    }

    [Theory]
    [InlineData(BookingStatus.Confirmed)]
    [InlineData(BookingStatus.Rejected)]
    public async Task GetBookingByIdAsync_AfterProcessing_ReturnsUpdatedInfo(BookingStatus status)
    {
        var created = await _service.CreateBookingAsync(CreateEvent().Id);
        var processedAt = created.CreatedAt.AddSeconds(2);
        Assert.True(_bookings.TryComplete(created.Id, status, processedAt));

        var booking = await _service.GetBookingByIdAsync(created.Id);

        Assert.Equal(created with { Status = status, ProcessedAt = processedAt }, booking);
    }

    [Fact]
    public async Task CreateBookingAsync_ForMissingEvent_ThrowsKeyNotFoundException()
    {
        var missingEventId = Guid.NewGuid();

        await Assert.ThrowsAsync<KeyNotFoundException>(() => _service.CreateBookingAsync(missingEventId));
        Assert.Empty(_bookings.GetPending());
    }

    [Fact]
    public async Task CreateBookingAsync_ForDeletedEvent_ThrowsKeyNotFoundException()
    {
        var eventId = CreateEvent().Id;
        Assert.True(_events.Delete(eventId));

        await Assert.ThrowsAsync<KeyNotFoundException>(() => _service.CreateBookingAsync(eventId));
        Assert.Empty(_bookings.GetPending());
    }

    [Fact]
    public async Task GetBookingByIdAsync_ForMissingBooking_ReturnsNull()
    {
        var missingBookingId = Guid.NewGuid();

        var booking = await _service.GetBookingByIdAsync(missingBookingId);

        Assert.Null(booking);
    }

    private Event CreateEvent()
    {
        var startAt = new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);

        return _events.Create(new Event
        {
            Title = "Встреча C#",
            StartAt = startAt,
            EndAt = startAt.AddHours(1)
        });
    }
}
