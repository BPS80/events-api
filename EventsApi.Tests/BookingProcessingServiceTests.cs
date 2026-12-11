using System.Diagnostics;
using EventsApi.DataAccess;
using EventsApi.Models;
using EventsApi.Services;
using Microsoft.Extensions.Logging.Abstractions;

namespace EventsApi.Tests;

public class BookingProcessingServiceTests
{
    [Fact]
    public async Task Processing_ConfirmsPendingBookingAndSetsProcessedAt()
    {
        var store = new InMemoryBookingStore();
        var booking = new Booking { EventId = Guid.NewGuid() };
        store.Add(booking);
        Assert.Equal(BookingStatus.Pending, store.GetById(booking.Id)!.Status);

        using var service = new BookingProcessingService(store, NullLogger<BookingProcessingService>.Instance);
        await service.StartAsync(CancellationToken.None);

        try
        {
            var elapsed = Stopwatch.StartNew();
            var stored = store.GetById(booking.Id)!;
            while (stored.Status == BookingStatus.Pending && elapsed.Elapsed < TimeSpan.FromSeconds(10))
            {
                await Task.Delay(TimeSpan.FromMilliseconds(50));
                stored = store.GetById(booking.Id)!;
            }

            Assert.Equal(BookingStatus.Confirmed, stored.Status);
            var processedAt = Assert.IsType<DateTime>(stored.ProcessedAt);
            Assert.Equal(DateTimeKind.Utc, processedAt.Kind);
            Assert.True(processedAt > stored.CreatedAt);
        }
        finally
        {
            await service.StopAsync(CancellationToken.None);
        }
    }
}
