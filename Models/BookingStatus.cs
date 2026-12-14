using System.Text.Json.Serialization;

namespace EventsApi.Models;

[JsonConverter(typeof(JsonStringEnumConverter<BookingStatus>))]
public enum BookingStatus
{
    Pending,
    Confirmed,
    Rejected
}
