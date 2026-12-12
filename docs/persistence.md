# Persistence

VSA has one persistence port, `IRepository<T, TId>` (`src/packs/Vsa/Kernel/Infrastructure/IRepository.cs`), and two adapters in the kernel: `InMemoryRepository<T, TId>` (the default) and `JsonFileRepository<T, TId>`. A module that needs another adapter writes it in `Infrastructure/` and registers it in its module class.

## The domain base

`Entity<TId>` (`src/packs/Vsa/Kernel/Domain/Entity.cs`) is the one domain base of VSA. It holds only `Id`. It has no behavior.

| Type | Constraint |
|---|---|
| `IRepository<T, TId>` | `where T : Entity<TId>` |
| `InMemoryRepository<T, TId>`, `InMemoryStore<T, TId>`, `JsonFileRepository<T, TId>` | `where T : Entity<TId>` |
| `VsaUnitTest.Repository<T, TId>()` | `where T : Entity<TId>` |

The repository needs `Id`, because `GetAsync(id)` and the in-memory store find an entity by its id. So the type of the repository inherits `Entity<TId>`.

VSA has no `AggregateRoot<TId>`. It was a base for EF Core, and EF Core is not in VSA. An aggregate base had no behavior, and only the repository constraint used it (issue #121).

## The port

| Member | Behavior |
|---|---|
| `GetAsync(id, ct)` | Gives the entity with this id, or `null` |
| `ListAsync(where, ct)` | Gives the entities that match the filter |
| `Add(entity)`, `Remove(entity)` | Records a change. The change has no effect before `SaveChangesAsync` |
| `SaveChangesAsync(ct)` | Writes all recorded changes |

`ListAsync` takes a `Func<T, bool>`, so an adapter filters the entities in memory. A query language cannot read a `Func`.

## The default adapter

`VsaKernel` registers `InMemoryRepository<T, TId>` as the open generic default of `IRepository<,>` (scoped). Each repository is a unit of work: it records its changes, and `SaveChangesAsync` writes them to `InMemoryStore<T, TId>`. The store is a singleton with a `ConcurrentDictionary`, so the entities stay between scopes. They do not stay after the app stops.

The test app `tests/Fixtures/Notes` uses the default: its module class registers no repository.

Risk: if an app forgets to register its real repository, it keeps its data only in memory.

## Replace the default for one entity

A module registers a closed `IRepository<T, TId>`. For one resolve, `Microsoft.Extensions.DependencyInjection` takes a closed registration before an open generic, in each order. The open descriptor close of the `Composer` does not change the kernel default.

```csharp
public sealed class OrdersModule : Module {
    protected override void Configure(IServiceCollection services) {
        services.AddJsonRepository<Order, OrderId>("Data/Orders", id => id.Value.ToString());
        services.AddScoped<IRepository<Customer, CustomerId>, CustomerRepository>();
    }
}
```

`AddJsonRepository<T, TId>(folder, nameOf)` registers a `JsonFileRepository<T, TId>`: one JSON file for each entity, `<folder>/<nameOf(id)>.json`. The repository has its own JSON options (`EntityJson`). The repository writes each file with a lock and a temporary file (`SafeFile`, a copy of the file access of `src/tooling/Files/SafeFile.cs`).

- Use one folder for each entity type: `ListAsync` reads each `*.json` file of the folder.
- A relative folder starts at the current directory of the process. To keep the files next to the app, give a full path, for example `Path.Combine(AppContext.BaseDirectory, "Data/Orders")`.
- The repository writes each property that has a getter and a setter or a backing field: a public or private setter, an `init` setter (also `Id`), or a get-only auto-property. A property with no setter and no backing field is a computed value, and the repository does not write it. So an entity with a private constructor and private setters (the shape of the Notes `Note`) and a record both work. An `Id` with the default value (for example `0`) is a correct id.
- Limit 1: a field that no written property covers (for example `readonly List<Line> lines` behind `public IReadOnlyList<Line> Lines => lines;`) stops the first save or read of that entity type with an `InvalidDataException` that names the field and the type.
- Limit 2: an entity needs a public constructor or a constructor with no parameters (a private one is sufficient). Else the first save or read stops with an `InvalidDataException` that says what to add.
- The read checks the id: if `nameOf(entity.Id)` does not give the name of the file, or the id is `null` or not in the file, the read stops. The read does not take a number from a JSON string.
- A file that exists and cannot be read into the entity stops the read with an `InvalidDataException` that names the file and the entity type. A setter or a constructor that throws stops the read in the same way. No read gives a silent `null` for an existing file. The engine makes its state files with the same class: it gives its own JSON reader and writer, with its tag converters (`JsonFiles.In`).

## Known limit: the scope

The default repositories are scoped. `LocalHost` keeps one scope for the full app run, so on a `LocalHost` there is one repository instance for each entity type for the life of the app. Its pending changes are a `List` with no lock. If a handler calls `Add` and then fails, its change stays, and the next `SaveChangesAsync` writes it. The scope of a message is a later topic of the clean-up plan.

## Unit tests

Unit tests use `InMemoryRepository<T, TId>` from `Umpire.Vsa.Testing.Unit`. It is the kernel class with the test extras `With(...)` and `SaveCount`. `VsaUnitTest` registers it for each `IRepository<T, TId>`. `Add` and `Remove` have no effect before `SaveChangesAsync`, as in a real adapter.

## Non-goals

- **No EF Core package.** EF Core does not run in Unity with IL2CPP. The game consumers keep their state in an ECS world, and write it as an event log and snapshots. A .NET server consumer can add EF Core in the `Infrastructure/` project of its module.

## Open questions

- Should VSA ship a snapshot adapter for `IRepository<T, TId>`?
