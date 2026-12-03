using EventsApi.Models;
using EventsApi.Utilities;
using EventsApi.DTOs;
using EventsApi.Exceptions;

namespace EventsApi.Services;

public class EventService : IEventService
{
    private readonly List<Event> _events = new();
    private readonly object _lock = new();

    public PaginatedResult<Event> GetAll(
        string? title = null,
        DateTime? from = null,
        DateTime? to = null,
        int page = 1,
        int pageSize = 10)
    {
        if (page < 1)
        {
            throw new EventValidationException("Номер страницы должен быть не меньше 1.");
        }

        if (pageSize < 1)
        {
            throw new EventValidationException("Размер страницы должен быть не меньше 1.");
        }

        lock (_lock)
        {
            IEnumerable<Event> query = _events;

            if (!string.IsNullOrWhiteSpace(title))
            {
                query = query.Where(e =>
                    e.Title.Contains(title, StringComparison.OrdinalIgnoreCase));
            }

            if (from is DateTime fromDate)
            {
                var fromUtc = DateTimeNormalizer.ToUtc(fromDate);
                query = query.Where(e => e.StartAt >= fromUtc);
            }

            if (to is DateTime toDate)
            {
                var toUtc = DateTimeNormalizer.ToUtc(toDate);
                query = query.Where(e => e.EndAt <= toUtc);
            }

            var totalCount = query.Count();
            var offset = ((long)page - 1) * pageSize;

            IReadOnlyList<Event> items = offset >= totalCount
                ? Array.Empty<Event>()
                : query.Skip((int)offset).Take(pageSize).Select(Copy).ToList();

            return new PaginatedResult<Event>(totalCount, items, page);
        }
    }

    public Event? GetById(Guid id)
    {
        lock (_lock)
        {
            var existingEvent = _events.Find(e => e.Id == id);

            return existingEvent is null ? null : Copy(existingEvent);
        }
    }

    public Event Create(Event newEvent)
    {
        lock (_lock)
        {
            var createdEvent = Copy(newEvent);
            ValidateDates(createdEvent.StartAt, createdEvent.EndAt);
            createdEvent.Id = Guid.NewGuid();

            _events.Add(createdEvent);

            return Copy(createdEvent);
        }
    }

    public bool Update(Guid id, Event updatedEvent)
    {
        lock (_lock)
        {
            var existingEvent = _events.Find(e => e.Id == id);

            if (existingEvent is null)
            {
                return false;
            }

            ValidateDates(updatedEvent.StartAt, updatedEvent.EndAt);

            existingEvent.Title = updatedEvent.Title;
            existingEvent.Description = updatedEvent.Description;
            existingEvent.StartAt = updatedEvent.StartAt;
            existingEvent.EndAt = updatedEvent.EndAt;

            return true;
        }
    }

    public bool Delete(Guid id)
    {
        lock (_lock)
        {
            return _events.RemoveAll(e => e.Id == id) > 0;
        }
    }

    private static void ValidateDates(DateTime startAt, DateTime endAt)
    {
        if (endAt <= startAt)
        {
            throw new EventValidationException("Дата окончания должна быть позже даты начала.");
        }
    }

    private static Event Copy(Event source)
    {
        return new Event
        {
            Id = source.Id,
            Title = source.Title,
            Description = source.Description,
            StartAt = source.StartAt,
            EndAt = source.EndAt
        };
    }
}
