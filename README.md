# Todo.Core

[![CI / Build & Test](https://github.com/Anna-Pishchalova/TodoSolution/actions/workflows/ci.yml/badge.svg)](https://github.com/Anna-Pishchalova/TodoSolution/actions/workflows/ci.yml)
[![Publish package to GitHub Packages](https://github.com/Anna-Pishchalova/TodoSolution/actions/workflows/publish-package.yml/badge.svg)](https://github.com/Anna-Pishchalova/TodoSolution/actions/workflows/publish-package.yml)

Учебная .NET-библиотека для работы со списком задач: добавление, удаление, поиск, отметка выполнения и сохранение/загрузка из JSON-файла.

- **Пакет в GitHub Packages:** https://github.com/Anna-Pishchalova/TodoSolution/packages
- **Платформа:** .NET 8 (`net8.0`)
- **CI/CD:** GitHub Actions — сборка, тесты, упаковка в `.nupkg` и публикация в GitHub Packages

## Структура решения

```
TodoSolution/
├── TodoSolution.sln
├── Todo.Core/                     # библиотека классов (net8.0)
│   ├── TodoItem.cs
│   ├── TodoList.cs
│   └── Todo.Core.csproj
├── Todo.Core.Tests/               # xUnit-тесты
│   ├── TodoItemTests.cs
│   ├── TodoListTests.cs
│   └── Todo.Core.Tests.csproj
├── .github/workflows/
│   ├── ci.yml                     # build + test + pack
│   └── publish-package.yml        # публикация в GitHub Packages
├── README.md
└── REPORT.md                      # отчёт по практическому занятию
```

## Возможности библиотеки

### TodoItem

| Метод / свойство | Назначение |
| --- | --- |
| `Id` | Уникальный идентификатор (`Guid`), создаётся автоматически |
| `Title` | Название задачи; пробелы по краям обрезаются |
| `IsDone` | Признак выполнения (по умолчанию `false`) |
| `MarkDone()` | Отметить задачу выполненной |
| `MarkUndone()` | Снять отметку выполнения |
| `Rename(string newTitle)` | Переименовать задачу (пустое имя запрещено) |

### TodoList

| Метод / свойство | Назначение |
| --- | --- |
| `Add(string title)` | Добавить задачу и вернуть её |
| `Remove(Guid id)` | Удалить задачу по `Id` (`true`, если задача была удалена) |
| `Find(string substring)` | Найти задачи по подстроке без учёта регистра |
| `Items` | Список задач только для чтения |
| `Count` | Количество задач |
| `Save(string path)` | Сохранить список в JSON-файл |
| `TodoList.Load(string path)` | Загрузить список из JSON-файла (статический метод) |

## Использование библиотеки

```csharp
using Todo.Core;

var list = new TodoList();

var milk = list.Add("Buy milk");
list.Add("  Read book  ");

milk.MarkDone();
milk.Rename("Buy oat milk");

var found = list.Find("milk");          // "Buy oat milk"
bool removed = list.Remove(milk.Id);    // true

// JSON-персистенция
list.Save("tasks.json");                // сохранить список в файл
TodoList loaded = TodoList.Load("tasks.json"); // загрузить список из файла
```

Пример `tasks.json`:

```json
[
  {
    "Id": "8d4b1f1e-5a5e-4a1e-9f0e-0d4a1d6b2f11",
    "Title": "Read book",
    "IsDone": false
  }
]
```

## Подключение пакета через NuGet

Пакет публикуется в GitHub Packages по адресу:

```
https://nuget.pkg.github.com/Anna-Pishchalova/index.json
```

Актуальная версия — `0.1.0` (указана в `Todo.Core/Todo.Core.csproj`).

### Вариант 1. Командная строка (dotnet CLI)

> GitHub Packages (NuGet) требует аутентификацию при установке пакета, даже если пакет публичный: без токена источник отвечает `401 Unauthorized`. В качестве пароля используется Personal Access Token — классический с областью `read:packages` либо fine-grained с правом `Packages: Read`.

1. Добавьте источник GitHub Packages:

```bash
dotnet nuget add source "https://nuget.pkg.github.com/Anna-Pishchalova/index.json" \
  --name github-todosolution \
  --username Anna-Pishchalova \
  --password <YOUR_GITHUB_PAT> \
  --store-password-in-clear-text
```

2. Установите пакет в свой проект:

```bash
dotnet add package Todo.Core --version 0.1.0 --source github-todosolution
```

Либо добавьте источник в `NuGet.config` рядом с проектом:

```xml
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <packageSources>
    <add key="github-todosolution" value="https://nuget.pkg.github.com/Anna-Pishchalova/index.json" />
  </packageSources>
  <packageSourceCredentials>
    <github-todosolution>
      <add key="Username" value="Anna-Pishchalova" />
      <add key="ClearTextPassword" value="%GITHUB_TOKEN%" />
    </github-todosolution>
  </packageSourceCredentials>
</configuration>
```

> Не храните токен в репозитории: используйте переменную окружения или `dotnet nuget add source`.

### Вариант 2. Visual Studio

1. `Tools → Options → NuGet Package Manager → Package Sources` → добавьте источник `https://nuget.pkg.github.com/Anna-Pishchalova/index.json`.
2. При установке пакета укажите `username = ваш логин GitHub` (например, `Anna-Pishchalova`) и `password = PAT` с правом чтения пакетов (`read:packages`).
3. В `NuGet Package Manager → Browse` выберите источник GitHub Packages, найдите `Todo.Core` и установите версию `0.1.0`.

После подключения используйте `using Todo.Core;` — пакет содержит сборку `Todo.Core.dll` и метаданные для IntelliSense.

## Локальная сборка и тесты

Требуется .NET SDK 8.0 или выше.

```bash
dotnet restore
dotnet build -c Release
dotnet test -c Release
dotnet pack Todo.Core/Todo.Core.csproj -c Release -o ./artifacts
```

## CI/CD

- **`ci.yml`** (`CI / Build & Test`) запускается на `push` и `pull_request` в ветку `main`: checkout → установка .NET 8 → кэш NuGet → restore → build → test → pack → сохранение `.nupkg` как артефакта.
- **`publish-package.yml`** (`Publish package to GitHub Packages`) запускается после успешного завершения CI (`workflow_run`, `conclusion == 'success'`): собирает `.nupkg` и публикует его в GitHub Packages командой `dotnet nuget push` с `secrets.GITHUB_TOKEN` и правом `packages: write`.
