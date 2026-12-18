namespace Todo.Core.Tests;

public class TodoListTests
{
    [Fact]
    public void Add_IncreasesCount()
    {
        var list = new TodoList();

        list.Add(" task ");

        Assert.Equal(1, list.Count);
        Assert.Equal("task", list.Items.First().Title);
    }

    [Fact]
    public void Remove_ById_Works()
    {
        var list = new TodoList();
        var item = list.Add("a");

        Assert.True(list.Remove(item.Id));
        Assert.Equal(0, list.Count);
    }

    [Fact]
    public void Remove_UnknownId_ReturnsFalse()
    {
        var list = new TodoList();
        list.Add("a");

        Assert.False(list.Remove(Guid.NewGuid()));
        Assert.Equal(1, list.Count);
    }

    [Fact]
    public void Find_ReturnsMatches()
    {
        var list = new TodoList();
        list.Add("Buy milk");
        list.Add("Read book");

        var found = list.Find("buy").ToList();

        Assert.Single(found);
        Assert.Equal("Buy milk", found[0].Title);
    }

    [Fact]
    public void Find_NullSubstring_ReturnsAllItems()
    {
        var list = new TodoList();
        list.Add("Buy milk");
        list.Add("Read book");

        var found = list.Find(null!).ToList();

        Assert.Equal(2, found.Count);
    }

    [Fact]
    public void Save_CreatesJsonFile()
    {
        var path = Path.Combine(Path.GetTempPath(), $"todo-{Guid.NewGuid():N}.json");
        try
        {
            var list = new TodoList();
            list.Add("Buy milk");

            list.Save(path);

            Assert.True(File.Exists(path));
            var json = File.ReadAllText(path);
            Assert.Contains("Buy milk", json);
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void SaveAndLoad_RestoresItemsWithState()
    {
        var path = Path.Combine(Path.GetTempPath(), $"todo-{Guid.NewGuid():N}.json");
        try
        {
            var list = new TodoList();
            var first = list.Add("Buy milk");
            var second = list.Add("Read book");
            first.MarkDone();

            list.Save(path);
            var loaded = TodoList.Load(path);

            Assert.Equal(2, loaded.Count);
            Assert.Equal(first.Id, loaded.Items[0].Id);
            Assert.Equal("Buy milk", loaded.Items[0].Title);
            Assert.True(loaded.Items[0].IsDone);
            Assert.Equal(second.Id, loaded.Items[1].Id);
            Assert.Equal("Read book", loaded.Items[1].Title);
            Assert.False(loaded.Items[1].IsDone);
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void Load_EmptyList_ReturnsEmptyTodoList()
    {
        var path = Path.Combine(Path.GetTempPath(), $"todo-{Guid.NewGuid():N}.json");
        try
        {
            new TodoList().Save(path);

            var loaded = TodoList.Load(path);

            Assert.Equal(0, loaded.Count);
            Assert.Empty(loaded.Items);
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void Save_EmptyPath_ThrowsArgumentException()
    {
        var list = new TodoList();

        Assert.Throws<ArgumentException>(() => list.Save(" "));
    }

    [Fact]
    public void Load_MissingFile_ThrowsFileNotFoundException()
    {
        var path = Path.Combine(Path.GetTempPath(), $"missing-{Guid.NewGuid():N}.json");

        Assert.Throws<FileNotFoundException>(() => TodoList.Load(path));
    }
}
