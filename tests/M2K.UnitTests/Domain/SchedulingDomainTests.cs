using M2K.Domain.Entities;
using M2K.Domain.Enums;
using M2K.Domain.Exceptions;
using Xunit;

namespace M2K.UnitTests.Domain;

public class SchedulingDomainTests
{
    [Fact]
    public void CrmTask_Creation_SetsCorrectDefaults()
    {
        var dueAt = DateTimeOffset.UtcNow.AddDays(2);
        var task = new CrmTask("Follow up with client", "Discuss proposal details", TaskPriority.High, dueAt);

        Assert.Equal("Follow up with client", task.Title);
        Assert.Equal("Discuss proposal details", task.Description);
        Assert.Equal(CrmTaskStatus.Pending, task.Status);
        Assert.Equal(TaskPriority.High, task.Priority);
        Assert.Equal(dueAt, task.DueAt);
        Assert.Null(task.AssignedToId);
        Assert.Null(task.CompletedAt);
    }

    [Fact]
    public void CrmTask_Lifecycle_TransitionsCorrectly()
    {
        var task = new CrmTask("Test Task", null, TaskPriority.Medium, DateTimeOffset.UtcNow.AddHours(4));
        var completedAt = DateTimeOffset.UtcNow;

        task.Complete(completedAt);
        Assert.Equal(CrmTaskStatus.Completed, task.Status);
        Assert.Equal(completedAt, task.CompletedAt);

        task.Reopen();
        Assert.Equal(CrmTaskStatus.Pending, task.Status);
        Assert.Null(task.CompletedAt);

        task.Cancel();
        Assert.Equal(CrmTaskStatus.Cancelled, task.Status);

        var newAssignee = Guid.NewGuid();
        task.AssignTo(newAssignee);
        Assert.Equal(newAssignee, task.AssignedToId);
    }

    [Fact]
    public void CalendarEvent_Creation_ValidatesTimeRange()
    {
        var start = DateTimeOffset.UtcNow.AddHours(1);
        var end = DateTimeOffset.UtcNow.AddHours(2);

        var ev = new CalendarEvent("Demo Presentation", "Product demo", CalendarEventType.Demo, start, end);

        Assert.Equal("Demo Presentation", ev.Title);
        Assert.Equal(CalendarEventType.Demo, ev.Type);
        Assert.Equal(start, ev.StartAt);
        Assert.Equal(end, ev.EndAt);
        Assert.False(ev.IsCancelled);

        // Invalid: end before start
        Assert.Throws<DomainException>(() =>
            new CalendarEvent("Invalid", null, CalendarEventType.Meeting, end, start));
    }

    [Fact]
    public void CalendarEvent_Cancel_SetsIsCancelled()
    {
        var ev = new CalendarEvent("Meeting", null, CalendarEventType.Meeting,
            DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddMinutes(30));

        ev.Cancel();
        Assert.True(ev.IsCancelled);
    }
}
