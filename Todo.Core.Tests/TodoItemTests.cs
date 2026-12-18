namespace Todo.Core.Tests;

public class TodoItemTests
{
    [Fact]
    public void Constructor_TrimsTitleAndAssignsId()
    {
        var item = new TodoItem("  Buy milk  ");

        Assert.NotEqual(Guid.Empty, item.Id);
        Assert.Equal("Buy milk", item.Title);
        Assert.False(item.IsDone);
    }

    [Fact]
    public void Constructor_NullTitle_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new TodoItem(null!));
    }

    [Fact]
    public void MarkDoneAndUndone_ChangesIsDone()
    {
        var item = new TodoItem("Task");

        item.MarkDone();
        Assert.True(item.IsDone);

        item.MarkUndone();
        Assert.False(item.IsDone);
    }

    [Fact]
    public void Rename_TrimsNewTitle()
    {
        var item = new TodoItem("Old");

        item.Rename("  New title  ");

        Assert.Equal("New title", item.Title);
    }

    [Fact]
    public void Rename_EmptyTitle_ThrowsArgumentException()
    {
        var item = new TodoItem("Task");

        Assert.Throws<ArgumentException>(() => item.Rename("   "));
    }
}
