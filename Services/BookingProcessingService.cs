using EventsApi.DataAccess;
using EventsApi.Models;

namespace EventsApi.Services;

public class BookingProcessingService(
    InMemoryBookingStore bookingStore,
    ILogger<BookingProcessingService> logger) : BackgroundService
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan ProcessingDelay = TimeSpan.FromSeconds(2);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(PollInterval);

        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                foreach (var booking in bookingStore.GetPending())
                {
                    await ProcessBookingAsync(booking.Id, stoppingToken);
                }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Штатная остановка приложения во время ожидания.
        }
    }

    private async Task ProcessBookingAsync(Guid bookingId, CancellationToken stoppingToken)
    {
        try
        {
            await Task.Delay(ProcessingDelay, stoppingToken);
            stoppingToken.ThrowIfCancellationRequested();

            if (bookingStore.TryComplete(bookingId, BookingStatus.Confirmed, DateTime.UtcNow))
            {
                logger.LogInformation("Бронь {BookingId} подтверждена.", bookingId);
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogError(exception, "Ошибка при обработке брони {BookingId}.", bookingId);
        }
    }
}
