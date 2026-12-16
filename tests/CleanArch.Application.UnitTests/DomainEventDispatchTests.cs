using CleanArch.Domain.Common;
using CleanArch.Domain.Entities;
using CleanArch.Domain.Enums;
using CleanArch.Domain.Events;
using CleanArch.Infrastructure.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace CleanArch.Application.UnitTests;

public sealed class DomainEventDispatchTests
{
    private static readonly DateTime Now = new(2026, 5, 1, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task SaveChanges_PublishesAndClearsDomainEvents()
    {
        var publisher = new RecordingPublisher();
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase("UnitTests_" + Guid.NewGuid().ToString("N"))
            .Options;
        await using var db = new ApplicationDbContext(options, publisher);
        var list = TodoList.Create("Groceries", "user-1", Now);
        list.AddItem("Milk", null, Priority.High, null, Now);
        db.TodoLists.Add(list);

        await db.SaveChangesAsync();

        Assert.Equal(2, publisher.Events.Count);
        Assert.IsType<TodoListCreatedEvent>(publisher.Events[0]);
        Assert.IsType<TodoItemCreatedEvent>(publisher.Events[1]);
        Assert.Empty(list.DomainEvents);
    }

    private sealed class RecordingPublisher : IPublisher
    {
        public List<object> Events { get; } = new();

        public Task Publish(object notification, CancellationToken cancellationToken = default)
        {
            Events.Add(notification);
            return Task.CompletedTask;
        }

        public Task Publish<TNotification>(TNotification notification, CancellationToken cancellationToken = default)
            where TNotification : INotification
        {
            Events.Add(notification);
            return Task.CompletedTask;
        }
    }
}
