using EventsApi.Models;
using EventsApi.Services;
using EventsApi.Exceptions;

namespace EventsApi.Tests;

public class EventServiceTests
{
    [Fact]
    public void Create_AssignsIdAndStoresEvent()
    {
        // Arrange
        var service = new EventService();
        var startAt = new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);
        var newEvent = new Event
        {
            Title = "Встреча C#",
            StartAt = startAt,
            EndAt = startAt.AddHours(1)
        };

        // Act
        var created = service.Create(newEvent);

        // Assert
        Assert.NotEqual(Guid.Empty, created.Id);
        Assert.Equal(newEvent.Title, created.Title);
        Assert.Equal(newEvent.StartAt, created.StartAt);
        Assert.Equal(newEvent.EndAt, created.EndAt);
        Assert.Equal(created.Id, Assert.Single(service.GetAll().Items).Id);
    }

    [Fact]
    public void GetById_ReturnsExistingEvent()
    {
        // Arrange
        var service = new EventService();
        var startAt = new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);
        var created = service.Create(new Event
        {
            Title = "Семинар",
            StartAt = startAt,
            EndAt = startAt.AddHours(1)
        });

        // Act
        var found = service.GetById(created.Id);

        // Assert
        Assert.NotNull(found);
        Assert.Equal(created.Id, found.Id);
        Assert.Equal(created.Title, found.Title);
    }

    [Fact]
    public void GetById_ReturnsNullWhenEventDoesNotExist()
    {
        // Arrange
        var service = new EventService();
        var missingId = Guid.NewGuid();

        // Act
        var found = service.GetById(missingId);

        // Assert
        Assert.Null(found);
    }

    [Fact]
    public void GetAll_ReturnsAllStoredEventsOnFirstPage()
    {
        // Arrange
        var service = new EventService();
        var first = service.Create(CreateEvent("Встреча C#"));
        var second = service.Create(CreateEvent("Семинар"));

        // Act
        var result = service.GetAll();

        // Assert
        Assert.Equal(1, result.Page);
        Assert.Equal(2, result.TotalCount);
        Assert.Equal(2, result.Count);
        Assert.Equal(new[] { first.Id, second.Id }, result.Items.Select(item => item.Id));
    }

    [Fact]
    public void Update_ChangesStoredEventAndPreservesId()
    {
        // Arrange
        var service = new EventService();
        var created = service.Create(CreateEvent("Семинар"));
        var changes = CreateEvent("Встреча .NET");
        changes.Description = "Обновлённое описание";
        changes.StartAt = changes.StartAt.AddHours(2);
        changes.EndAt = changes.EndAt.AddHours(2);

        // Act
        var updated = service.Update(created.Id, changes);

        // Assert
        Assert.True(updated);
        var stored = Assert.Single(service.GetAll().Items);
        Assert.Equal(created.Id, stored.Id);
        Assert.Equal(changes.Title, stored.Title);
        Assert.Equal(changes.Description, stored.Description);
        Assert.Equal(changes.StartAt, stored.StartAt);
        Assert.Equal(changes.EndAt, stored.EndAt);
    }

    [Fact]
    public void Update_ReturnsFalseWhenEventDoesNotExist()
    {
        // Arrange
        var service = new EventService();
        var existing = service.Create(CreateEvent("Семинар"));
        var missingId = Guid.NewGuid();
        var changes = CreateEvent("Встреча .NET");

        // Act
        var updated = service.Update(missingId, changes);

        // Assert
        Assert.False(updated);
        var stored = Assert.Single(service.GetAll().Items);
        Assert.Equal(existing.Id, stored.Id);
        Assert.Equal(existing.Title, stored.Title);
    }

    [Fact]
    public void Delete_RemovesOnlyRequestedEvent()
    {
        // Arrange
        var service = new EventService();
        var toDelete = service.Create(CreateEvent("Встреча C#"));
        var toKeep = service.Create(CreateEvent("Семинар"));

        // Act
        var deleted = service.Delete(toDelete.Id);

        // Assert
        Assert.True(deleted);
        Assert.Equal(toKeep.Id, Assert.Single(service.GetAll().Items).Id);
    }

    [Fact]
    public void Delete_ReturnsFalseAndKeepsEventsWhenIdDoesNotExist()
    {
        // Arrange
        var service = new EventService();
        var existing = service.Create(CreateEvent("Семинар"));
        var missingId = Guid.NewGuid();

        // Act
        var deleted = service.Delete(missingId);

        // Assert
        Assert.False(deleted);
        Assert.Equal(existing.Id, Assert.Single(service.GetAll().Items).Id);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void GetAll_IgnoresEmptyOrWhitespaceTitle(string title)
    {
        // Arrange
        var service = new EventService();
        var meeting = service.Create(CreateEvent("Встреча C#"));
        var seminar = service.Create(CreateEvent("Семинар"));

        // Act
        var result = service.GetAll(title: title);

        // Assert
        Assert.Equal(2, result.TotalCount);
        Assert.Equal(new[] { meeting.Id, seminar.Id }, result.Items.Select(item => item.Id));
    }

    [Fact]
    public void GetAll_FiltersTitleByPartialMatchIgnoringCase()
    {
        // Arrange
        var service = new EventService();
        var meeting = service.Create(CreateEvent("Встреча C#"));
        service.Create(CreateEvent("Семинар"));

        // Act
        var result = service.GetAll(title: "ВСТРЕЧ");

        // Assert
        Assert.Equal(meeting.Id, Assert.Single(result.Items).Id);
        Assert.Equal(1, result.TotalCount);
    }

    [Fact]
    public void GetAll_IncludesEventsStartingAtFrom()
    {
        // Arrange
        var service = new EventService();
        service.Create(CreateEvent("Раннее событие", startHour: 9));
        var meeting = service.Create(CreateEvent("Встреча C#"));

        // Act
        var result = service.GetAll(from: meeting.StartAt);

        // Assert
        Assert.Equal(meeting.Id, Assert.Single(result.Items).Id);
    }

    [Fact]
    public void GetAll_IncludesEventsEndingAtTo()
    {
        // Arrange
        var service = new EventService();
        var meeting = service.Create(CreateEvent("Встреча C#"));
        service.Create(CreateEvent("Позднее событие", endHour: 12));

        // Act
        var result = service.GetAll(to: meeting.EndAt);

        // Assert
        Assert.Equal(meeting.Id, Assert.Single(result.Items).Id);
    }

    [Fact]
    public void GetAll_AppliesAllFiltersTogether()
    {
        // Arrange
        var service = new EventService();
        var meeting = service.Create(CreateEvent("Встреча C#"));
        service.Create(CreateEvent("Встреча .NET", endHour: 12));
        service.Create(CreateEvent("Встреча команды", startHour: 9));
        service.Create(CreateEvent("Семинар"));

        // Act
        var result = service.GetAll("ВСТРЕЧ", meeting.StartAt, meeting.EndAt);

        // Assert
        Assert.Equal(meeting.Id, Assert.Single(result.Items).Id);
        Assert.Equal(1, result.TotalCount);
    }

    [Fact]
    public void GetAll_PaginatesFilteredEventsAndCountsAllMatches()
    {
        // Arrange
        var service = new EventService();
        service.Create(CreateEvent("Встреча C#"));
        service.Create(CreateEvent("Семинар"));
        var secondMeeting = service.Create(CreateEvent("Встреча .NET"));
        service.Create(CreateEvent("Встреча команды"));

        // Act
        var result = service.GetAll(title: "ВСТРЕЧ", page: 2, pageSize: 1);

        // Assert
        Assert.Equal(2, result.Page);
        Assert.Equal(3, result.TotalCount);
        Assert.Equal(1, result.Count);
        Assert.Equal(secondMeeting.Id, Assert.Single(result.Items).Id);
    }

    [Fact]
    public void GetAll_ReturnsEmptyPageWhenOffsetExceedsTotalCount()
    {
        // Arrange
        var service = new EventService();
        service.Create(CreateEvent("Семинар"));

        // Act
        var result = service.GetAll(page: int.MaxValue, pageSize: int.MaxValue);

        // Assert
        Assert.Equal(int.MaxValue, result.Page);
        Assert.Equal(1, result.TotalCount);
        Assert.Equal(0, result.Count);
        Assert.Empty(result.Items);
    }

    [Theory]
    [InlineData(9)]
    [InlineData(10)]
    public void Update_RejectsEndAtNotAfterStartAtWithoutChangingStoredEvent(int endHour)
    {
        // Arrange
        var service = new EventService();
        var created = service.Create(CreateEvent("Семинар"));
        var changes = CreateEvent("Встреча .NET", endHour: endHour);

        // Act
        var error = Record.Exception(() => { service.Update(created.Id, changes); });

        // Assert
        Assert.Equal(
            "Дата окончания должна быть позже даты начала.",
            Assert.IsType<EventValidationException>(error).Message);
        var stored = Assert.Single(service.GetAll().Items);
        Assert.Equal(created.Id, stored.Id);
        Assert.Equal(created.Title, stored.Title);
        Assert.Equal(created.StartAt, stored.StartAt);
        Assert.Equal(created.EndAt, stored.EndAt);
    }

    [Theory]
    [InlineData(9)]
    [InlineData(10)]
    public void Create_RejectsEndAtNotAfterStartAtWithoutStoringEvent(int endHour)
    {
        // Arrange
        var service = new EventService();
        var newEvent = CreateEvent("Семинар", endHour: endHour);

        // Act
        var error = Record.Exception(() => { service.Create(newEvent); });

        // Assert
        Assert.Equal(
            "Дата окончания должна быть позже даты начала.",
            Assert.IsType<EventValidationException>(error).Message);
        Assert.Empty(service.GetAll().Items);
    }

    private static Event CreateEvent(string title, int startHour = 10, int endHour = 11)
    {
        return new Event
        {
            Title = title,
            StartAt = new DateTime(2026, 12, 1, startHour, 0, 0, DateTimeKind.Utc),
            EndAt = new DateTime(2026, 12, 1, endHour, 0, 0, DateTimeKind.Utc)
        };
    }
}
