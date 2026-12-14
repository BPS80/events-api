using EventsApi.Models;

namespace EventsApi.DTOs;

public record BookingInfo(
    Guid Id,
    Guid EventId,
    BookingStatus Status,
    DateTime CreatedAt,
    DateTime? ProcessedAt);
