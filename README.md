# ChatRoom Legacy Code Exam

Starter project for a Software Engineering exam on maintaining legacy code.
The source is taken from the supplied SoftUni exam skeleton. This repository
contains the starting point, not a completed solution.

Read the [exam instructions](docs/05.Working-with-Legacy-Code-Exam.docx).

## Get your own working copy

1. Fork [this repository](https://github.com/Nik-Sun/ChatRoom-Legacy-Code-Exam)
   to your GitHub account.
2. Clone your fork to your computer and open `ChatRoom.sln`.
3. Keep your changes in your own repository and submit its GitHub URL.

## Starting point and environment

- The five projects currently target **.NET 6**. Upgrading all of them to
  **.NET 10 LTS** is part of the exam and has not been done for you.
- Install the .NET 10 SDK and an IDE that supports it, or use the .NET CLI.
- The web application uses SQL Server. Its default connection string targets
  SQL Server Express LocalDB on Windows; configure a local SQL Server instance
  if you use a different environment.
- Tests have an Entity Framework Core InMemory setup in
  `ChatRoom.Tests.Common`. They must not require a running SQL Server instance.
- Service interfaces, service implementations and test bodies are incomplete.
  Some service files refer to model namespaces that are not yet present.
  Completing the model organization, project references and namespaces is
  part of extracting the service layer.
- The initial Entity Framework Core package versions are inconsistent between
  projects. Align compatible versions during the upgrade.
- Make database operations asynchronous where appropriate and complete the
  room-owner functionality for adding and removing members.

After completing the required upgrade and project changes, verify from the
solution directory:

```text
dotnet restore ChatRoom.sln
dotnet build ChatRoom.sln
dotnet test ChatRoom.sln
dotnet run --project ChatRoom.WebApp
```

Use the development URL printed by the application. The supplied launch
profile uses `https://localhost:13369` and `http://localhost:13370`.

## Application overview

ChatRoom provides registration, login, chat rooms, room membership and messages.
The existing controllers contain database operations and business logic that
must be extracted into services. The exam also requires completing room-owner
actions for adding and removing members.

The supplied seed contains these demonstration accounts, with the username
also used as the password:

| Username | Password |
| --- | --- |
| guest | guest |
| guest2 | guest2 |
| maria | maria |

## Submission

Submit the URL of your own GitHub repository containing the complete solution,
implemented tests and updated README. Include your name and class, required
SDK version, local database setup, run/test instructions and a short description
of your changes in the README. Ensure the teacher can access the repository.

Do not commit build outputs, IDE caches, database files or personal credentials.
Passing empty test methods does not meet the testing requirement.

## Student solution

**Name / class:** _<fill in your name and class>_

### Requirements

- .NET SDK **10.0.100 or later 10.0.x** (pinned in `global.json`; built and tested with 10.0.300).
  The pin matters: without it, a machine with a .NET 11 preview SDK builds with that preview.
- SQL Server Express **LocalDB** (`(localdb)\MSSQLLocalDB`), installed with Visual Studio 2026 (the first Visual Studio release that supports .NET 10).
- Tests use EF Core InMemory and need no SQL Server.

### Database setup

The database `ChatRoom` is created with its seed data automatically on first start
(`EnsureCreatedAsync` in `Program.cs`). The connection string is in
`ChatRoom.WebApp/appsettings.json`. If you have an old `ChatRoom` database from the
.NET 6 version, drop it first:

```text
sqlcmd -S "(localdb)\MSSQLLocalDB" -Q "DROP DATABASE ChatRoom"
```

### Run and test

```text
dotnet restore ChatRoom.sln
dotnet build ChatRoom.sln
dotnet test ChatRoom.sln
dotnet run --project ChatRoom.WebApp
```

Open https://localhost:13369 and log in as `guest` / `guest`.

### Changes

**Framework upgrade (.NET 6 → .NET 10 LTS)**

- All five projects now target `net10.0`. `global.json` pins the SDK to 10.0.x.
- EF Core, SqlServer, InMemory and Identity packages are aligned to **10.0.16**. Previously they were a mix of 6.0.11 and 7.0.0.
  The 11.x packages are newer, but they target .NET 11 and are not compatible.
- Removed packages:
  - `Microsoft.AspNetCore.Identity` 2.2.0: obsolete, and the source of critical transitive CVEs.
  - `Mvc.Razor.RuntimeCompilation`: unused and obsolete in .NET 10.
  - `VisualStudio.Web.CodeGeneration.Design`: scaffolding only.
  - `Diagnostics.EntityFrameworkCore`: there are no migrations.
  - `Moq`: unused.
- Test packages updated: NUnit 4.6.1, NUnit3TestAdapter 5.2.0, NUnit.Analyzers 4.15, Microsoft.NET.Test.Sdk 18.13, coverlet 10.1.1.
- `dotnet list package --vulnerable` reports no vulnerable packages.

**Service layer**

- `ChatService`, `HomeService`, `MessageService` and `UserService` now contain all database access and business rules.
- Service models live in `ChatRoom.Services/Models/{ChatRoom,Message,Home,User}`.
- Services take plain user ids, not `ClaimsPrincipal`, and return `OperationResult` / `ServiceResult<T>`.
- Controllers inject only the service interfaces and translate results into `NotFound` / `Unauthorized` / redirects. The status codes and the order of checks are the same as before.
- The services are registered in DI in `Program.cs`.

**Async**

- Every database operation uses EF Core async APIs and is awaited from the controllers.
- There is no `Task.Run`, `.Result` or `.Wait()`. This includes `TestDb`, which used `.Wait()` before.

**Room membership**

- AddUser POST, and RemoveUser GET, POST and view are implemented.
- Only the room owner can manage members. This is checked on the server.
- The room and the user must exist, and duplicate adds are rejected.
- The owner is not listed for removal and cannot be removed, which would otherwise lock the owner out of their own room.
- After a change, the app redirects to the room details with the updated member list.

**Bugs and traps fixed**

- `EnsureCreated()` ran inside the `DbContext` constructor, so every request made a synchronous DB call. It now runs once at startup.
- Messages could be posted to any room by any user, and a missing room caused a 500. Posting now requires membership.
- MVC POST actions did not validate anti-forgery tokens. They now use `[AutoValidateAntiforgeryToken]`.
- Creating a room saved twice, which was not atomic. It now saves once.
- Deleting a room now loads its members and messages, so the delete cascades correctly on every provider.
- The user lists for Add and Remove sent full `ChatUser` entities, including password hashes, to the view. They now use `UserServiceModel`.
- Two JavaScript errors were fixed: the Details scroll script with no messages, and `addClass.js` with no `<aside>` element.
- `TestDb` now uses GUID database names instead of `DateTime.Now.Ticks`, and builds users without blocking.
- An `EF.Find` call inside a LINQ projection was removed.
- Nullable warnings are fixed (build: 0 warnings).

**Tests:** 30 NUnit tests over the InMemory `TestDb` cover the following:

- room details, creation, deletion and editing
- a user's rooms
- messages
- add and remove candidate lists
- successful add and remove
- duplicate adds
- invalid room and invalid user
- non-owner attempts

## Source

Original teaching material: SoftUni / Software University, Software Engineering
course, Working with Legacy Code exam skeleton. The original ChatRoom project
is at <https://github.com/SoftUni/ChatRoom>. Existing third-party license files
are retained in `ChatRoom.WebApp/wwwroot/lib`.
