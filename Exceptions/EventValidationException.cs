namespace EventsApi.Exceptions;

public sealed class EventValidationException(string message) : Exception(message)
{
}
