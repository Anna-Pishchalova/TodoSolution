# Отчёт по практическому занятию № 3

## 7.1. Номер и название практического занятия

Практическое занятие № 3. **«Проектирование и публикация .NET-библиотеки с CI/CD»**.

Профессиональный модуль: ПМ.02 «Осуществление интеграции программных модулей».
Междисциплинарный курс: МДК 02.02 «Инструментальные средства разработки программного обеспечения».
Специальность: 09.02.07 «Информационные системы и программирование».

Выполнила: Пищалова Анна, группа ПР-24.106 (GitHub: Anna-Pishchalova).

## 7.2. Цели практического занятия

Освоить процесс проектирования, тестирования, сборки и автоматической публикации .NET-библиотеки с использованием GitHub Actions и GitHub Packages.

Общие компетенции:

- ОК 01 — выбирать способы решения задач профессиональной деятельности применительно к различным контекстам;
- ОК 02 — использовать современные средства поиска, анализа и интерпретации информации и информационные технологии для выполнения задач профессиональной деятельности;
- ОК 09 — пользоваться профессиональной документацией на государственном и иностранном языках.

Профессиональные компетенции:

- ПК 2.3 — выполнять отладку программного модуля с использованием специализированных программных средств.

В результате выполнения работы получен практический опыт разработки проекта с CI/CD; освоены умения использовать систему контроля версий, получать код с заданной функциональностью и степенью качества, разрабатывать код программного модуля на современных языках программирования; усвоены знания об основных принципах процесса разработки ПО и подходах к интегрированию программных модулей.

## 7.3. Ход выполнения работы

### 7.3.1. Структура проекта

Репозиторий: https://github.com/Anna-Pishchalova/TodoSolution

```
TodoSolution/
├── .github/
│   └── workflows/
│       ├── ci.yml                      # CI: build + test + pack
│       └── publish-package.yml         # CD: публикация .nupkg в GitHub Packages
├── Todo.Core/                          # библиотека классов .NET 8 (net8.0)
│   ├── Todo.Core.csproj
│   ├── TodoItem.cs                     # модель задачи
│   └── TodoList.cs                     # список задач + JSON-персистенция
├── Todo.Core.Tests/                    # xUnit-проект .NET 8
│   ├── Todo.Core.Tests.csproj          # ссылка на Todo.Core
│   ├── TodoItemTests.cs                # тесты TodoItem
│   └── TodoListTests.cs                # тесты TodoList и Save/Load
├── .gitignore
├── README.md                           # инструкция по подключению пакета через NuGet
├── REPORT.md                           # настоящий отчёт
└── TodoSolution.sln
```

Решение `TodoSolution.sln` содержит два проекта:

- `Todo.Core` — классическая библиотека классов (Class Library), платформа `net8.0`, `ImplicitUsings` и `Nullable` включены, `GeneratePackageOnBuild=false` (упаковка выполняется явной командой `dotnet pack`), `PackageId=Todo.Core`, `Version=0.1.0`;
- `Todo.Core.Tests` — тестовый проект xUnit (`xunit 2.9.3`, `xunit.runner.visualstudio 3.1.5`, `Microsoft.NET.Test.Sdk 17.14.1`, `coverlet.collector 6.0.4`), подключённый к библиотеке через `ProjectReference`.

Разработка велась в Git: в ветке `main` создана ветка `feature/todo-core`, изменения закоммичены и отправлены на GitHub, после прохождения CI Pull Request влит в `main`, что запустило повторный CI и публикацию пакета.

### 7.3.2. Код библиотеки

**`Todo.Core/Todo.Core.csproj`**

```xml
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <GeneratePackageOnBuild>false</GeneratePackageOnBuild>
    <PackageId>Todo.Core</PackageId>
    <Version>0.1.0</Version>
    <Authors>Pishchalova Anna</Authors>
    <Company>io.natk</Company>
    <Description>Simple Todo core library with JSON persistence (for practice)</Description>
    <PackageRequireLicenseAcceptance>false</PackageRequireLicenseAcceptance>
    <PackageReadmeFile>README.md</PackageReadmeFile>
    <RepositoryUrl>https://github.com/Anna-Pishchalova/TodoSolution</RepositoryUrl>
    <RepositoryType>git</RepositoryType>
  </PropertyGroup>

  <ItemGroup>
    <None Include="..\README.md" Pack="true" PackagePath="\" />
  </ItemGroup>

</Project>
```

**`Todo.Core/TodoItem.cs`**

```csharp
using System.Text.Json.Serialization;

namespace Todo.Core;

public class TodoItem
{
    [JsonInclude]
    public Guid Id { get; private set; } = Guid.NewGuid();

    [JsonInclude]
    public string Title { get; private set; }

    [JsonInclude]
    public bool IsDone { get; private set; }

    public TodoItem(string title)
    {
        Title = title?.Trim() ?? throw new ArgumentNullException(nameof(title));
    }

    public void MarkDone() => IsDone = true;

    public void MarkUndone() => IsDone = false;

    public void Rename(string newTitle)
    {
        if (string.IsNullOrWhiteSpace(newTitle))
        {
            throw new ArgumentException("Title required", nameof(newTitle));
        }

        Title = newTitle.Trim();
    }
}
```

**`Todo.Core/TodoList.cs`**

```csharp
using System.Text.Json;

namespace Todo.Core;

public class TodoList
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    private readonly List<TodoItem> _items = new();

    public IReadOnlyList<TodoItem> Items => _items.AsReadOnly();

    public int Count => _items.Count;

    public TodoItem Add(string title)
    {
        var item = new TodoItem(title);
        _items.Add(item);
        return item;
    }

    public bool Remove(Guid id) => _items.RemoveAll(i => i.Id == id) > 0;

    public IEnumerable<TodoItem> Find(string substring) =>
        _items.Where(i => i.Title.Contains(substring ?? string.Empty, StringComparison.OrdinalIgnoreCase));

    public void Save(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new ArgumentException("Path required", nameof(path));
        }

        var json = JsonSerializer.Serialize(Items, JsonOptions);
        File.WriteAllText(path, json);
    }

    public static TodoList Load(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new ArgumentException("Path required", nameof(path));
        }

        var json = File.ReadAllText(path);
        var items = JsonSerializer.Deserialize<List<TodoItem>>(json, JsonOptions) ?? new List<TodoItem>();

        var list = new TodoList();
        list._items.AddRange(items);
        return list;
    }
}
```

Самостоятельное задание — JSON-персистенция — реализовано с помощью `System.Text.Json`:

- `Save(string path)` сериализует `IReadOnlyList<TodoItem>` в отформатированный JSON и записывает в файл;
- `TodoList.Load(string path)` читает JSON-файл и возвращает новый экземпляр `TodoList` с восстановленными задачами (сохраняются `Id`, `Title`, `IsDone`);
- свойства `TodoItem` с приватными сеттерами помечены `[JsonInclude]`, поэтому десериализация восстанавливает состояние, не нарушая инкапсуляцию;
- на пустой путь выбрасывается `ArgumentException`, на отсутствующий файл — `FileNotFoundException`.

### 7.3.3. Код тестов

**`Todo.Core.Tests/Todo.Core.Tests.csproj`**

```xml
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <IsPackable>false</IsPackable>
    <IsTestProject>true</IsTestProject>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.14.1" />
    <PackageReference Include="xunit" Version="2.9.3" />
    <PackageReference Include="xunit.runner.visualstudio" Version="3.1.5" />
    <PackageReference Include="coverlet.collector" Version="6.0.4" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="..\Todo.Core\Todo.Core.csproj" />
  </ItemGroup>

  <ItemGroup>
    <Using Include="Xunit" />
  </ItemGroup>

</Project>
```

**`Todo.Core.Tests/TodoListTests.cs`**

```csharp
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
```

**`Todo.Core.Tests/TodoItemTests.cs`**

```csharp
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
```

Локальный запуск `dotnet test -c Release`: **15 тестов, все пройдены** (0 ошибок, 0 предупреждений).

### 7.3.4. Конфигурация workflows

**`.github/workflows/ci.yml`** — CI: checkout → установка .NET SDK 8.0.x → кэширование NuGet → restore → build (Release) → test → pack → сохранение `.nupkg` как артефакта.

```yaml
name: CI / Build & Test

on:
  push:
    branches: [ main ]
  pull_request:
    branches: [ main ]

jobs:
  build:
    runs-on: ubuntu-latest
    steps:
      - name: Checkout
        uses: actions/checkout@v4

      - name: Setup .NET
        uses: actions/setup-dotnet@v4
        with:
          dotnet-version: '8.0.x'

      - name: Cache NuGet packages
        uses: actions/cache@v4
        with:
          path: ~/.nuget/packages
          key: ${{ runner.os }}-nuget-${{ hashFiles('**/*.csproj', '**/packages.lock.json') }}
          restore-keys: |
            ${{ runner.os }}-nuget-

      - name: Restore
        run: dotnet restore

      - name: Build
        run: dotnet build --no-restore -c Release

      - name: Test
        run: dotnet test --no-build -c Release --verbosity normal

      - name: Pack
        run: dotnet pack Todo.Core/Todo.Core.csproj -c Release -o ./artifacts

      - name: Upload NuGet package artifact
        uses: actions/upload-artifact@v4
        with:
          name: nuget-package
          path: ./artifacts/*.nupkg
```

**`.github/workflows/publish-package.yml`** — CD: запускается только после успешного завершения CI (`workflow_run`, `conclusion == 'success'`), пересобирает пакет и публикует `.nupkg` в GitHub Packages с помощью `secrets.GITHUB_TOKEN` (`permissions: packages: write`).

```yaml
name: Publish package to GitHub Packages

on:
  workflow_run:
    workflows: ["CI / Build & Test"]
    types:
      - completed

jobs:
  publish:
    if: ${{ github.event.workflow_run.conclusion == 'success' }}
    runs-on: ubuntu-latest
    permissions:
      contents: read
      packages: write
    steps:
      - name: Checkout
        uses: actions/checkout@v4

      - name: Setup .NET
        uses: actions/setup-dotnet@v4
        with:
          dotnet-version: '8.0.x'

      - name: Restore
        run: dotnet restore

      - name: Build (Release)
        run: dotnet build -c Release --no-restore

      - name: Pack
        run: dotnet pack Todo.Core/Todo.Core.csproj -c Release -o ./artifacts

      - name: List artifacts
        run: ls -la ./artifacts || true

      - name: Push package to GitHub Packages (NuGet)
        run: dotnet nuget push ./artifacts/*.nupkg --source "https://nuget.pkg.github.com/${{ github.repository_owner }}/index.json" --api-key ${{ secrets.GITHUB_TOKEN }} --skip-duplicate
```

### 7.3.5. Результаты выполнения CI/CD

| Workflow | Событие | Результат | Ссылка |
| --- | --- | --- | --- |
| CI / Build & Test | Pull Request #1 (`feature/todo-core` → `main`) | успешно: restore, build, test 15/15, pack, upload-artifact | https://github.com/Anna-Pishchalova/TodoSolution/actions/runs/50198903948 |
| CI / Build & Test | push в `main` после слияния Pull Request #1 | успешно: restore, build, test 15/15, pack, upload-artifact | https://github.com/Anna-Pishchalova/TodoSolution/actions/runs/50199053027 |
| Publish package to GitHub Packages | `workflow_run` после успешного CI | успешно: `Pushing Todo.Core.0.1.0.nupkg` → `Your package was pushed.` | https://github.com/Anna-Pishchalova/TodoSolution/actions/runs/50199022893 |
| Publish package to GitHub Packages | `workflow_run` после успешного CI в `main` | успешно: версия `0.1.0` уже опубликована, шаг пропущен (`--skip-duplicate`) | https://github.com/Anna-Pishchalova/TodoSolution/actions/runs/50199166914 |

Публикация подтверждена страницей пакета: **Todo.Core 0.1.0 (Latest)** — https://github.com/Anna-Pishchalova/TodoSolution/pkgs/nuget/Todo.Core

Опубликованный пакет в GitHub Packages: https://github.com/Anna-Pishchalova/TodoSolution/packages

Pull Request: https://github.com/Anna-Pishchalova/TodoSolution/pull/1

Инструкция по подключению пакета через NuGet (источник `https://nuget.pkg.github.com/Anna-Pishchalova/index.json`, настройка `NuGet.config`, команда `dotnet add package Todo.Core --version 0.1.0`, шаги для Visual Studio, пример использования библиотеки) приведена в файле [`README.md`](README.md).

## 7.4. Краткий вывод

В ходе практического занятия спроектирована и опубликована .NET-библиотека `Todo.Core` для работы со списком задач. Выполнены все пункты задания: создан репозиторий на GitHub, организована структура решения из библиотеки и отдельного xUnit-проекта тестов, реализованы классы `TodoItem` и `TodoList`, написаны 15 unit-тестов, все они проходят успешно. Настроен CI (`ci.yml`), который на каждый push и Pull Request автоматически восстанавливает зависимости, собирает проект в конфигурации Release, запускает тесты и упаковывает `.nupkg`. Настроен CD (`publish-package.yml`), который после успешного CI публикует пакет в GitHub Packages с использованием `secrets.GITHUB_TOKEN`. Дополнительно реализовано самостоятельное задание — сохранение и загрузка списка задач в/из JSON-файла (`Save`/`Load` на `System.Text.Json`) с тестами, а также подготовлен `README.md` с инструкцией по подключению пакета через NuGet.

В результате получен практический опыт сквозной разработки библиотеки с автоматической сборкой, тестированием, упаковкой и публикацией, закреплены умения работы с Git, GitHub Actions, NuGet и модульным тестированием xUnit.
