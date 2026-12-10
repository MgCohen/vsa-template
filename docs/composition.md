# Composition: the app, the pack, the kernel and the hosts

An app starts with one chain on all hosts: `await AppBuilder<MyApp>.WithHost(host).Run()`. The app class selects one pack. The entry (`Program.cs`, a Unity shell, a test) selects the host, gives it the arguments and holds the chain. The pack joins the architecture (for the rule engine), the kernel (the install of the architecture) and the host (the platform). All registrations go to `IServiceCollection`, so module code does not know which container the app uses.

## Startup shape

```
AppBuilder<TApp>.WithHost(host)              claims the host for this app
├─ WithModules, WithSettings, WithServices, WithStep, WithApp      the extension points
└─ Run()                                     one time; returns the running TApp
   ├─ app = new TApp()                       or the factory of WithApp
   ├─ services = host.CreateServices()
   ├─ new Composer(app.Kernel, types, arguments, settings)
   │  ├─ .Then(HostStep)                     host.Configure
   │  ├─ .Then(each WithServices and WithStep, in order)
   │  └─ .Compose(services)                  see "What the Composer does"
   ├─ provider = host.BuildProvider(services)
   └─ app.Start(host, provider)
      ├─ host.Start(provider, AppStop)       the host work: operation, web, signals
      ├─ State = Running
      └─ OnStart()

the stop (app.Stop or AppStop.Request)
├─ State = Stopping
├─ OnStop()
├─ host.Dispose()
├─ State = Stopped
└─ app.Completion gives the exit code
```

The calls go one way. The builder calls `CreateServices`, `Configure` (through the host step) and `BuildProvider` on the host, and the app calls `Start` and `Dispose`. The host calls only `AppStop.Request`. If the composition throws, `Run()` disposes the host and gives the error to its caller.

```csharp
// App/Program.cs
return await AppBuilder<ShopApp>.WithHost(new WebHost(args)).Run();

// App/ShopApp.cs: the VSA kernel
public class ShopApp : App<VsaKernel>;

// The console host
return await AppBuilder<ToolApp>.WithHost(new ConsoleHost(args)).Run();

// Custom root services: one more link of the chain
return await AppBuilder<ShopApp>
    .WithHost(new WebHost(args))
    .WithServices(services => services.AddSingleton<ShopClock>())
    .Run();
```

`Program.cs` holds the chain of the builder and has no other code. It imports `Umpire.Kernels` (`AppBuilder<TApp>`) and the namespace of the host (`Umpire.Hosts.Web` or `Umpire.Hosts.Console`). The app class file imports `Umpire.Kernels` (`App<TKernel>`) and `Umpire.Vsa.Composition` (`VsaKernel`). The concept record `App` is in `Umpire.Architecture.Blocks`, and the app class file does not import that namespace. So `App` in the app class file is the class `Umpire.Kernels.App`.

## The kernel types

| Type | Package | Job |
|---|---|---|
| `IApp` | Umpire.Kernels | `State`, `Completion` and `Stop(exitCode)`: the control of a running app, for example for a shell |
| `App`, `App<TKernel>` | Umpire.Kernels | The lifecycle of one run and its `Kernel`: `Completion` (the exit code), `State`, `Stop(exitCode)`, `DisposeAsync()`. `await app` gives the exit code. `App<TKernel>` makes one kernel |
| `AppBuilder<TApp>` | Umpire.Kernels | The chain that makes and runs one app: `WithHost`, the `With…` extension points, `Run()` |
| `Composer`, `ICompositionStep` | Umpire.Kernels | The fixed install order, and the one extension type of the composition (see "What the Composer does") |
| `IAppEntry<TKernel>` | Umpire.Kernels | The entry of an app: the engine and the analyzers read its kernel from it |
| `Kernel` | Umpire.Kernels | The install point of an architecture: the public `Install` calls the protected `Configure` |
| `Core` | Umpire.Kernels | The kernel of the core services: `HostArguments`, `AppTypes`, `AppStop`, `[AutoRegister]` |
| `HostArguments` | Umpire.Kernels | The read-only key/value list of the host arguments. A key is not case-sensitive, and the last value of a key wins |
| `AppHost` | Umpire.Kernels | The platform: its arguments, `CreateServices`, `Configure`, `BuildProvider`, `Start`, `Dispose` |
| `AppState` | Umpire.Kernels | `Stopped`, `Running` or `Stopping` |
| `AppStop` | Umpire.Kernels | A singleton service. `Request(exitCode)` stops the app. The first request gives the exit code |
| `ISerializer`, `Serialized` | Umpire.Kernels (namespace `Umpire.Serialization`) | The one reader of the inputs of the app. A host gives a `Serialized(Key, Content)`: the key (`{group}/{name}` or `{name}`) and the values. `serializer.FromJson<IRequest>` finds the request type by its key and binds the values |
| `Module`, `Module<TSettings>` | Umpire.Kernels | The module class at the top of a module folder: the public `Install` and the protected `Configure`. `Order` 1. A module class with no registrations is one line: `public sealed class PingModule : Module;` |
| `AppTypes` | Umpire.Kernels | The one type source: the modules and their types |

The VSA pack adds `VsaKernel` (`src/packs/Vsa/Kernel/VsaKernel.cs`), `Plugin` and `Plugin<TSettings>` (the module class of a plugin module, `Order` 0) in Umpire.Vsa.Composition. Each type argument is a class with `new()`, so IL2CPP keeps one shared generic code.

## The app class

`umpire new app <Name>` writes `App/<Name>App.cs`. The app class is the one entry of the app: the runtime starts it, and the rule engine reads its kernel from the metadata (see "Find the definition" in `architecture-engine.md`). It names no definition and no host. The app class has the lifecycle only. It has no install point.

| Member | Default | Override to |
|---|---|---|
| `OnStart()` | Nothing | Run code after the start of the host. `Services` is set |
| `OnStop()` | Nothing | Run code before the host disposes the services |

To add app rules, derive a definition from `VsaDefinition`, override `Rules`, and put it in a `Definition/` project (see `architecture-engine.md`).

| Lifecycle member | Use |
|---|---|
| `AppBuilder<TApp>.WithHost(host).Run()` | Makes the app, composes the services, starts the host work, calls `OnStart`. Returns the running app |
| `app.Completion` | A `Task<int>` that ends with the exit code when the app stops. `await app` gives the same value. For an app that no builder ran, it throws: "<App> does not run. Run it with AppBuilder<App>.WithHost(host).Run()." |
| `app.Stop(exitCode)` | Stops the app and returns when the run is stopped |
| `app.DisposeAsync()` | `Stop()`, then waits for `Completion` |
| `State` | `Running` from the start of the host work until the stop |
| `Services` | The services of the running app, else `null` |

One app object has one run. A second `Run()` of one builder is an error, and an app object that ran is an error for the next builder (`WithApp(() => app)`). A host is for one app: a second `WithHost` with the same host is an error. A stopped app does nothing: its `Stop` does not stop another app. To run again, make a new chain with a new host, so a new app runs in the same process.

| `AppBuilder<TApp>` link | Kind | Default |
|---|---|---|
| `WithHost(host)` | Static, the start | Required. Claims the host. Only `Run()` disposes the host: a chain with no `Run()` leaves it to its caller |
| `WithModules(provider)` | Extension point | `ScannedModules` |
| `WithSettings(providers)` | Extension point | No call, or no providers: the `.umpireconfig` of the output folder (see "Module settings"). An app with no settings gives `new NoSettings()` |
| `WithServices(configure)` | Extension point, can repeat | None. `configure` gets the services, and in its second form also the `AppTypes` |
| `WithStep(step)` | Extension point, can repeat | None. An `ICompositionStep` |
| `WithApp(create)` | Extension point | The constructor of `TApp` with no parameters (public or not) |
| `Run()` | Terminal, one time | Returns the running `TApp` |

A package adds its own link as an extension method on `AppBuilder<TApp>` that calls the public links, for example `WithServices`.

### One stop path

The app has two stop entries. `app.Stop()` is for the code that owns the run: a Unity shell, `Program.cs`, a test. `AppStop.Request(code)` is for the code inside the app: a module, a handler, a service. Both entries go to the same stop.

```text
any source ──► AppStop.Request(code)
                 └─► App posts the stop to the app thread
                       └─► OnStop ─► host.Dispose ─► State = Stopped ─► Completion
app.Stop() on the app thread ──► the stop runs inline: no post, no wait
app.Stop() on another thread ──► request, then wait until Stopped
```

| App thread | Where the stop runs |
|---|---|
| `Run()` on a thread with a `SynchronizationContext` | That context. `Run()` keeps `SynchronizationContext.Current` |
| `Run()` on a thread with no context | The thread pool |

- Do not block a thread with a `SynchronizationContext` on `Completion` (`.Wait()`, `.GetAwaiter().GetResult()`): the stop is posted to that thread, so the wait does not end. Use `await`. `Program.cs` has no context, so `return await` is safe.
- The inline rule prevents a deadlock. `Stop()` on the Unity main thread does not wait for work that it posted to the main thread.
- A stop request during `Run()`, for example in `OnStart`, runs after `Run()` returns.
- The first request gives the exit code. Each app has its own `AppStop`, so a request of another app does not stop it.
- `Stop()` in host work only requests the stop, and returns. The stop waits for the host work, so a wait in `Stop()` is a deadlock. Host work is the console operation and each HTTP request of `WebHost`. Code inside the app uses `AppStop.Request`.
- `ConsoleHost` runs the operation on the thread pool, so the operation does not continue on the app thread.
- If `OnStop` or `host.Dispose` throws, `Stop()` gives the error to its caller, and `Completion` ends with the error. A stop on the thread pool also writes the error to the app log. A stop on an app thread gives the error to its `SynchronizationContext`.
- If the console operation cancels itself, the exit code is 1. A cancel from the stop is not an error.

| Stop source | Exit code of `Completion` |
|---|---|
| `app.Stop(code)` | `code` (default 0) |
| `AppStop.Request(code)`, from app code | `code` |
| The end of the console operation | The exit code of the response |
| Ctrl+C, or SIGTERM (console and web hosts) | 0 |
| `IHostApplicationLifetime.StopApplication()` (web host) | 0 |

Code inside the app uses the same call in all hosts:

```csharp
sealed class QuitHandler(AppStop stop) : CommandHandler<QuitCommand, Done> {
    public override Task<Result<Done>> HandleAsync(IEnvelope<QuitCommand> envelope) {
        stop.Request(envelope.Message.ExitCode);
        return Task.FromResult<Result<Done>>(new Done());
    }
}
```

## The hosts

A host is the platform. It keeps its arguments, gives the service collection and the provider, and starts the host work. It does not wait. It knows no modules and no settings: they are links of the builder. The custom root services of an app are a link too (`WithServices`); a host adds only the services of its platform (`Configure`).

| Host | Package | Use |
|---|---|---|
| `AppHost` | Umpire.Kernels | A `ServiceProvider` with the host arguments. Exposes no operation |
| `LocalHost` | Umpire.Kernels | Local method calls: `host.Send(request)`. Does no host work |
| `ConsoleHost` | Umpire.Hosts.Console | The host arguments bind the request. Runs one request, then `AppStop.Request(exitCode)` |
| `WebHost` | Umpire.Hosts.Web | ASP.NET Core: one catch-all HTTP route (`/api/{**name}`) for the operations, and the views |
| `UnityHost` | `vsa-unity` | A Unity app. Its `Configure` adds the Unity `ILoggerFactory` and the main thread `Dispatch` |

| `AppHost` member | Kind | Default |
|---|---|---|
| `AppHost()`, `AppHost(string[] args)` | Constructors | No arguments, or the arguments of the entry. A derived host keeps them in the protected `Args` |
| `CreateServices()` | Protected virtual | `new ServiceCollection()`. `WebHost` gives the collection of `WebApplicationBuilder` |
| `Arguments(args)` | Protected virtual | `HostArguments.Read(args)`: the Umpire options only, `--Key=Value` and `--Key Value`. The host ignores other arguments |
| `Configure(services, types)` | Protected virtual | Nothing. The services of the platform. The host step runs it after the modules (see "What the Composer does") |
| `BuildProvider(services)` | Protected virtual | `BuildServiceProvider`. `WebHost` builds the `WebApplication` |
| `Start(services, stop)` | Protected virtual | Nothing. Starts the host work, and sends each stop source to `stop.Request` |
| `Dispose()` | Virtual | Disposes the provider |

The builder and the app call the protected members through internal forwarders of `AppHost`. Thus an override in each assembly is `protected override`.

- A host reads the arguments in `Arguments(args)`. The base host reads only `--Key=Value` and `--Key Value`, and it ignores other arguments, for example `-batchmode`, `-logFile path` or a path. So the raw arguments of a Unity player do not stop the start. `ConsoleHost` overrides it: it gives only the arguments from the first option to the base, so the words that select the request are not values.
- `ConsoleHost.BuildProvider` calls the base, then selects the request from the words before the first option, because it needs the serializer. `ConsoleHost.Start` starts the request and listens for Ctrl+C and SIGTERM.
- `WebHost.CreateServices` gives `Args` to `WebApplication.CreateBuilder`, and ASP.NET Core reads them. The builder gives `Arguments(Args)` to the `Composer`, so `HostArguments` has the same values on each host. ASP.NET Core registers its own `IConfiguration` (`appsettings.json`, environment, `args`), and a web module can use it. `WebHost.Configure` adds the Razor services if the app has a views root. `WebHost.BuildProvider` builds the `WebApplication` and maps the API route and the views. `WebHost.Start` calls `StartAsync`, connects `ApplicationStopping` to `AppStop`, and listens for Ctrl+C and SIGTERM. `WebHost.Dispose` calls `StopAsync`.
- `WebHost` turns off the native console lifetime, so only the stop path of the app reacts to Ctrl+C.
- `AppHost` does no OS work, so a Unity app does not listen for Ctrl+C.
- Each platform host has a public constructor with no parameters and one with the arguments.

## LocalHost: local method calls

`LocalHost` is the transport of local method calls. The caller runs the app on the host, then sends requests to the host. `Run()` returns when the host is ready to send.

```csharp
public class ToolApp : App<VsaKernel>;

var host = new LocalHost();
var app = AppBuilder<ToolApp>.WithHost(host).Run();
Result<PingResponse> typed = host.Send(new PingRequest("Ann"));
IMessageResult untyped = host.Send((object)new PingRequest("Ann"));
await app.DisposeAsync();
```

| Member | Project | Gives |
|---|---|---|
| `Send(object)`, `SendAsync(object, ct)` | Umpire.Kernels (`LocalHostApps`) | `IMessageResult`: `Value` (the response), `Error` |
| `Send(IRequest<T>)`, `SendAsync(IRequest<T>, ct)` | Umpire.Vsa.Composition (`LocalRequests`) | `Result<T>` |

- Each `Send` is an extension method on `LocalHost`. Another host has no `Send`: the compiler refuses the call.
- The caller keeps the host that it gave to `WithHost`. The app keeps no public host member.
- Two requests with one key do not stop the start: only an input with that key gives the error `request.ambiguous`.
- `LocalHost.Start` keeps the list of the handled messages (`HandledMessages`) and opens one service scope for the run. It sets the context of that scope (`ScopeContext`) to the `SynchronizationContext` of `Start`, and joins the scope to the router (`docs/presenter-events.md`, "Scopes"). `Send` checks that the message is an `IRequest` with a request handler (a host exposes only requests), and it publishes the message on the bus of that scope. The stop disposes the scope after the last send.
- Each send of one run shares the scope, so a scoped service (for example a presenter) keeps its state from `Run` to the stop. A new run opens a new scope. Sends at the same time also share the scoped services: a `LocalHost` is for one client, and a scoped service of an app that sends from many threads must be safe for that.
- The stop waits for each send in progress. A send that waits for the context of the scope (a post that did not start) ends as canceled, so a stop on the thread of that context does not wait for it.
- `CompileHost` (the analyzer entry) is an `AppHost`, not a `LocalHost`: the compiler sends from many threads at the same time, so it opens a new scope for each send and does not join the router.
- A message that is not a handled request gives `InvalidOperationException`: "<host> does not expose <type>. A host exposes only requests". A host does not expose commands.
- A `Send` before `Run()` or after the stop gives `InvalidOperationException`: "<host> does not run. Run the app with this host before Send."
- The typed `Send` is more specific than `Send(object)`, so the compiler selects it for a request when the file imports `Umpire.Vsa.Composition`. To read the value of `IMessageResult`, cast `Value` to the response type when `Error` is `null`.
- The synchronous `Send` waits for the task. The default runner (`InlineRunner`) completes the task on the thread of the caller. If a handler waits for the `SynchronizationContext` of the caller, use `SendAsync`.
- The app class names no host, so each entry gives its own host to the same app class: `AppBuilder<ToolApp>.WithHost(new LocalHost()).Run()` in a test, `AppBuilder<ToolApp>.WithHost(new ConsoleHost(args)).Run()` in `Program.cs`. The rule engine refuses only an app class with an open kernel argument (`AppClass.KernelsOf`).

## What the Composer does

```
Composer.Compose(services)                                fixed order
├─ new Core(arguments).Install(services, types)            Umpire.Kernels
│  ├─ HostArguments                                         keep one that exists, else the given one
│  ├─ AppTypes, AppStop                                     singletons
│  └─ auto-register                                         each [AutoRegister] type
├─ kernel.Install(services, types)                          calls Configure(services, types). VsaKernel:
│  ├─ AddRequestHandlers                                    each kind adds its sender and calls AddPipeline
│  ├─ AddEventHandlers, AddCommandHandlers
│  ├─ AddPresenters
├─ settings = new ModuleSettings(providers)                 the providers of WithSettings
├─ module.Install(services, settings)                       each module, in Order, then by name
│  ├─ Module                                                Configure(services)
│  └─ Module<TSettings>, Plugin<TSettings>                  get the settings, then Configure(services, settings)
├─ CloseOpenDescriptors(services, types)                   closed descriptors for each open one (see "Open generics")
├─ each step, in order: the host step (host.Configure), then each WithServices and WithStep
└─ DefaultLogging                                          if no logger exists: NullLoggerFactory, ILogger<> -> Logger<>
```

The order is inside the `Composer`, so a host or a step cannot change it. A step comes after the modules, so a `Replace` in a step wins. An open generic that a step registers does not close. A module replaces a default with `services.Replace<TService, TImplementation>()` (Umpire.Kernels). A pack variant kernel derives from `VsaKernel`, overrides the protected `Configure` and calls `base.Configure` first. An app that owns its container calls `new Composer(kernel, types, arguments, settings).Then(steps).Compose(services)` with its own services. A caller of Composer runs the start check of the bus itself.

The core uses only `Microsoft.Extensions.Logging.Abstractions` for logs. It adds the null logger last, with `TryAdd`, so a logger of a module, of a step, of the host `Configure` or of ASP.NET Core wins. If an app adds a logger after the composition, it must replace `ILoggerFactory`. The core does not call `AddLogging`, so it registers no `IOptions<>`. If a service registers an `ILoggerProvider` and no service registers an `ILoggerFactory`, the composition stops with an error, because the null logger ignores each provider.

## Definitions and transports

A module defines its requests, commands, events, handlers and presenters one time. The same code works on every host. The host selects only the transports:

| Kind | Part | `AppHost` | `LocalHost` | `ConsoleHost` | `WebHost` |
|---|---|---|---|---|---|
| Definition | Messages, `IBus` | Yes | Yes | Yes | Yes |
| Definition | Presenters | Yes | Yes | Yes | Yes |
| Transport | Method call: `host.Send(request)` | No | Yes | No | No |
| Transport | Command line: one request | No | No | Yes | No |
| Transport | HTTP API: one catch-all route, and the path `/api/{group}/{name}` selects the request | No | No | No | Yes |
| Transport | Views (`ViewsRoot`): Razor components | No | No | No | Yes |

```
Presenter → IBus.Publish(request) → hub → RequestHandler<,>                       every host
API client → HTTP /api/{group}/{name} → Serialized → ISerializer → hub → RequestHandler<,>          web host
Command line → {group} {name} --arg value → Serialized → ISerializer → hub → RequestHandler<,>   console host
Caller → host.Send(request) → hub → RequestHandler<,>                           local host
```

A request is the message that comes from outside the app. A command is the message between features, so a host does not expose commands. Each host reads its own input with the serializer (`ISerializer`, `src/framework/Kernel/Serialization/`): the key (the route tail or the command line words) and the values go in a `Serialized(Key, Content)`, and `serializer.FromJson<IRequest>` finds the request type by its key `{group}/{name}` or `{name}` and binds the values. Then the host publishes the request on the bus of the scope. The core registers the serializer (`AddSerializer` in `Core`, which scans the converters), with `RequestConverter`, a `Converter<IRequest>` that takes only the requests with a handler. The hosts read only the serializer, so they know no VSA type. `ConsoleHost` has the protected virtual `Exposes(Type request)`, a filter of the requests that it exposes: `EngineConsoleHost` exposes only a `JobRequest`. `ToolHost` reads the positional command line. The exit code of `ConsoleHost` comes from the protected virtual `ExitCodeOf(result)`.

```csharp
public interface IRequest<TResponse> : IMessage<TResponse> where TResponse : IResponse;

public sealed record ListNotesRequest : IRequest<ListNotesResponse> {
    public static Effect Effect => Effect.Read;
}
```

| Member | Default | Web | Console |
|---|---|---|---|
| `Group` | The module name, kebab case | Route segment | First word, optional |
| `Name` | The type name with no `Request` suffix, kebab case | Route segment | Second word, optional |
| `Effect` | `Write` | The HTTP method: `Read` is GET, `Write` or no `Effect` is POST, `Delete` is DELETE. A wrong method gives 405 with the `Allow` header | Not used |

A request declares `Group`, `Name` and `Effect` as public static properties, by convention. `TypeKeys` reads `Group` and `Name` by reflection, so the same request works on each target. `Umpire.Vsa.dll` has one build, `netstandard2.0`, so `IRequest<TResponse>` has no `static virtual` members.

- `Effect` is in `Umpire.Messages.Contracts` (#199).
- A response that implements `IExitCode` gives the exit code of the console. An error gives 1. Else the code is 0.
- If the app has one request, the console words are optional. Else the console needs the name, or the group and the name.
- `IResponse` is the marker of a response type. `IRequest<TResponse>` and `RequestHandler<,>` require it. The build files of the package `Umpire` also use it to find the contract files of a slice.

## AppTypes finds the parts of the app

`AppTypes` (Umpire.Kernels) reads 2 sources and keeps each loaded assembly that references a given assembly:

| Source | Finds |
|---|---|
| The loaded assemblies | Unity: all script assemblies load when the domain starts |
| The `.dll` files in `AppContext.BaseDirectory` | .NET: a module assembly loads only when code uses one of its types |

- The scan reads the metadata of a file with `System.Reflection.Metadata`. It loads only the files that reference the assembly.
- A file that the runtime cannot load by name (not in `deps.json`) is not part of the app. The scan ignores it.
- Each source finds nothing where it does not apply, so the scan has no Unity case.
- If an assembly has types that do not load, the scan keeps the types that load (`ReflectionTypeLoadException`).
- The scan skips each assembly that references `nunit.framework`: a test assembly is not part of the app.
- To select other modules, give a module provider to `WithModules` (`IModuleProvider`). The default is `ScannedModules` (the scan). `FixedModules(params Module[])` is a list by hand. It refuses a module type or a module name that it has two times. A custom provider calls `scan.In(assemblies)` to scan only some assemblies, for example a host that runs several apps in one process. `scan.In` does not skip an assembly that references `nunit.framework`: the provider selects its assemblies itself.
- A provider gets only the module scan (`ModuleScan`), not the `AppTypes` instance. Reason: the type scans of `AppTypes` read the assemblies of the modules, so a provider that read them would ask for its own modules again.
- `Run()` makes one `AppTypes` instance: `new AppTypes(provider, app.GetType().Assembly)`. The instance keeps the types of each assembly and the assemblies that reference each assembly, so it reads each assembly one time. The assemblies of the modules and the assembly of the app class are the scope of each other type scan (handlers, presenters, views, `[AutoRegister]`), so `Registered()` and `ConcreteTypesOf` read the same assemblies. The architecture check says where a type can be. An app that composes with the `Composer` gives its own `AppTypes`, for example a test that scans only its modules. A new chain makes a new instance, so it also finds the assemblies that loaded later.
- `LoadedTypes.Of(assembly)` (Umpire.Kernels, namespace `Umpire.Utility`) is the one load-safe read of the types of an assembly. The kernel, the unit test base and the rule engine use it.

| Member | Gives |
|---|---|
| `new AppTypes(provider, appAssembly)` | The one constructor. With no provider, it uses `ScannedModules`. `AppBuilder<TApp>` gives the assembly of the app class (the root project) |
| `Modules` | The modules of the provider, in order |
| `IModuleProvider.Modules(scan)` | The modules of the app. `ScannedModules` gives `scan.All()`, `FixedModules` gives its list |
| `ModuleScan.All()`, `ModuleScan.In(assemblies)` | One module for each module class of the scan, or of the given assemblies |
| `ConcreteTypesOf(baseType)` | The concrete classes that derive from `baseType`, in the assemblies of the modules and the assembly of the app class. A type in another assembly, for example a test assembly, is not found |
| `Registered()`, `Implementations(baseType)` | The marked types in the assemblies of the modules and the assembly of the app class (see "One discovery path") |

| Part | Scan for | Rule |
|---|---|---|
| Module root | A reference to `Umpire.Kernels`, or to an assembly with an abstract `Module` base (for example `Plugin` in `Umpire.Vsa.Composition`) | One class that inherits `Module` in each namespace (`ModuleRoot.Create`) |
| Views root | The assemblies of the modules and of the app class (`ConcreteTypesOf(typeof(ViewsRoot))`) | One component that inherits `ViewsRoot` |

The modules are in order of `Module.Order`, then by name: a plugin (`Order` 0) comes before a module (`Order` 1). If the app has a views root, the views run in that process. Two views roots stop the build.

## One discovery path

`AppTypes` finds the types of the modules one time. Each layer registration reads the same result. It reads the root assembly and each layer assembly of a module, so a module that is one assembly (for example one Unity `.asmdef`) also works. Each send goes through a pipeline (`docs/handler-pipeline.md`).

```text
AppTypes.Registered()
├─ each concrete class with [AutoRegister]     closed class: as it is
│  (on the class, a base class or an interface) open class: closed for each [AutoClose] type that fits
└─ the core step                               registers each type and each marked base
   The layer registrations                     add only the sender, the pipeline and the checks
```

| Marker | Side | Meaning |
|---|---|---|
| `[AutoRegister(lifetime)]` | Open or closed class, its base class or its interface | VSA registers each concrete class. Lifetime default: `Scoped`. |
| `[AutoClose]` | Type argument, its base class or its interface | Closes open generic types over this type. A struct or a concrete class. |
| `[assembly: AutoClose(typeof(int))]` | Type argument | A type that cannot have the attribute. |

The markers are in `Umpire.Kernels`, folder `Markers/`, namespace `Umpire.Markers`. `MarkedTypes` reads them by full name. They are the only markers of the core, because the scan needs them on each host.

The template bases have `[AutoRegister]`: `CommandHandler<,>`, `RequestHandler<,>`, `IntegrationEventHandler<>`, `Validator<>`, the four hook bases and `Presenter`. A class that derives from one of them needs no marker.

```csharp
[AutoClose]
public interface IResource;

public readonly record struct Health(int Value) : IResource;

sealed class ChangeResourceHandler<T> : CommandHandler<ChangeResourceCommand<T>, int>
    where T : struct, IResource { ... }                     // closed for Health, Mana

[AutoRegister]
public interface IDamageRule;
sealed class DamageRule<T> : IDamageRule where T : struct, IWeapon { ... }   // closed for Sword, Dagger

[AutoRegister(Lifetime.Singleton)]
sealed class WeaponCache<T> where T : struct, IWeapon { ... }
```

### Rules

| Rule | Detail |
|---|---|
| Registration | The class itself, and each base class or interface with the marker. |
| One instance | Each marked base resolves the class itself, so a scope has one instance. |
| Type arguments | `[AutoClose]` types, assembly types and the constructor walk. |
| Constraints | `class`, `struct`, `new()`, `unmanaged` and each type constraint. |
| Parameters | One or more. Each parameter gets each `[AutoClose]` type that fits. |
| No marker | VSA does not close or register the class. |
| No type argument fits | The start stops, with a message, except for an open handler (see below). |
| Owner | A layer registration can register a class first. The core step does not replace it. |

`AppTypes` is a singleton service. `Implementations(typeof(TBase))` gives a `ServiceImplementation(Service, Implementation)` for each registered type that derives from `TBase`, with that base as the service. A plugin reads its own types with it.

The type arguments of an open class are the marked types that meet each constraint of its generic parameters (`ConstraintTypeArguments`, internal). The check substitutes the other parameters, so `where TTo : IRate<TFrom>` works. An app cannot replace this source.

## Open generics

The container never closes a generic type itself. `CloseOpenDescriptors` replaces each open descriptor with closed descriptors before the build. Reason: Microsoft DI copies the type arguments by position, so it cannot close a nested shape such as `Entry<T> : IEntry<Put<T>>`. IL2CPP and NativeAOT also refuse a struct type argument that has no code at build time.

```text
Composer.Compose
└─ CloseOpenDescriptors(services, types)
   ├─ open descriptors       each module descriptor with an open ServiceType and ImplementationType
   ├─ 1. [AutoClose] types   each fit closes the implementation; each matching service is added
   ├─ declared messages      each open handler is closed for each concrete message of its shape
   ├─ 2. constructor walk    each closed parameter, or the item of IEnumerable<T>, is a closed request
   │                         OpenGenerics.Unify(open implementation, request) solves the type parameters
   │                         an open [AutoRegister] class also answers a request
   │                         repeat until no new type
   ├─ remove                 an open descriptor with one or more known closed forms
   ├─ remove duplicates      one descriptor for each (service, implementation), the last one stays
   └─ stop the start         an open [AutoRegister] class with no closed type, except an open handler
```

| Item | Rule |
|---|---|
| Lifetime | Each closed descriptor has the lifetime of its open descriptor. |
| Known closed form | A closed form that a module registers also counts. |
| No closed form | The open descriptor stays, and the container closes it at use. |
| Kernel and host descriptors | Not changed, for example `ILogger<>` of the null logger. |
| `Microsoft.Extensions` descriptors | Not changed: an open descriptor whose implementation is in a `Microsoft.Extensions.*` assembly stays open, for example `IOptions<>` of `AddLogging` in a module. |
| Duplicates | A module registration of a scanned class gives one list item. |
| Dispatch | The pipeline closes an open handler, validator or hook for a sent message with the same matcher. |

`OpenGenerics.Unify(openImplementation, service)` matches the closed service against each type that the open class implements: the class, its base classes and its interfaces. It solves each type parameter, then it checks each constraint itself, because IL2CPP does not check constraints in `MakeGenericType`.

```csharp
OpenGenerics.Unify(typeof(Entry<>), typeof(IEntry<Put<Coin>>));          // Entry<Coin>
OpenGenerics.Unify(typeof(Exchange<,>), typeof(IExchange<Gem, Coin>));    // Exchange<Gem, Coin>
OpenGenerics.Unify(typeof(Counter<>), typeof(ICounter<int>));             // null: int is not IAmount
```

### Open handlers

An open handler is an open class of a dispatch service: `IHandler<>`, `Validator<>` or a hook base of a pipeline. Each pipeline definition gives its message base and these services to the kernel (`IDispatchClose`). The message shape is the first type argument of the dispatch service.

| Open handler | Message shape | Result |
|---|---|---|
| `PutHandler<T> : CommandHandler<Put<T>, int>` | `Put<T>` | Dispatch closes it. No marker |
| `SwapHandler<TA, TB> : CommandHandler<Swap<TA, TB>, string>` | `Swap<TA, TB>` | Dispatch closes it. No marker |
| `JsCommandHandler<TResult> : CommandHandler<JsCommand<TResult>, TResult>` | `JsCommand<TResult>` | Dispatch closes it, for example for `AskConfirm : JsCommand<bool>` (`docs/js-interop.md`) |
| `Bad<T, U> : CommandHandler<Put<T>, int>` | `Put<T>`, no `U` | The start stops |

- If each type parameter of the class is in the message shape, the dispatch can close it, so the start does not stop.
- At start, each concrete message class of the module assemblies that has the shape closes the handler. The closed handler is registered as the scan registers it.
- If a send finds no handler, and an open handler has the shape but a type argument does not meet a constraint, the error names the handler, the message and the constraint:

```text
Till.Slices.Pick.PickCommand`1[System.Int32] has no handler in its pipeline. Till.Slices.Pick.PickHandler<T> cannot close for PickCommand`1: Int32 does not meet the constraints of T: struct, IAmount. Change the message, or change the constraints of the open handler.
```

`MessageTypes.Closed` (the dispatch close) supports more than one type parameter: `OpenGenerics.ForMessage` finds the message shape in the message, its base classes or its interfaces, then it solves each parameter.

### Start error

Each other open `[AutoRegister]` class with no closed type stops the start, for example a service:

```text
Shop.Domain.Rack<T> has no type argument. Mark a type that meets the constraints of T with [AutoClose], or remove [AutoRegister].
```

The check applies to each open `[AutoRegister]` class of the module assemblies. These are the only assemblies that the scan reads. A library type that an app may not use has no `[AutoRegister]`, or it is outside the module assemblies. Thus `[AutoRegister]` has no opt-out (MgCohen/vsa-template#214).

The guide with the use cases: https://claude.ai/artifact/5xxwYSBS2MNS3kupBP61rT (a private page). This file is the repository source.

### Reflection uses

Umpire uses reflection only in the places below. Each other part gets its types from `AppTypes`.

| Place | Use | Reason |
|---|---|---|
| `AppAssemblies` (Kernel) | `AppDomain.GetAssemblies`, `Assembly.Load`, `PEReader` | Finds the module assemblies. Only the `AppTypes` instance calls it |
| `LoadedTypes.Of` (Kernel, `Utility/`) | `GetTypes` | The one load-safe type read |
| `ModuleRoot.Create` (Kernel) | `Activator.CreateInstance` | Creates the module class. A class with no public constructor with no parameters stops the start, with a message |
| `OpenGenerics`, `ConstraintTypeArguments` (Kernel) | `MakeGenericType`, `GetFields` | Closes an open class: the scan, the descriptor close and the dispatch |
| `OpenDescriptors` (Kernel) | `GetConstructors`, `GetParameters` | The constructor walk and the declared message close of `CloseOpenDescriptors` |
| `MarkedTypes` (Kernel) | `GetCustomAttributesData` | Reads `[AutoRegister]` and `[AutoClose]` by name |
| `MessageRoute` (Messages.Handlers) | `MakeGenericMethod`, `Activator.CreateInstance` | Makes the envelope of the runtime message type, and creates the closed handler call of each handler |
| `HandlerCalls` (Messages.Handlers) | `MakeGenericType` | Closes each handler call of the pipeline from the handler type and the message type |
| `Pipeline` (Messages.Handlers) | `ActivatorUtilities.CreateInstance` | Creates the runner. A runner that it cannot create stops the send, with the pipeline and runner names |
| `PipelineRun` (Messages.Handlers) | `GetServiceOrCreateInstance` | Creates the steps and hooks from their types |
| `Views` (Hosts.Web) | `MakeGenericMethod` | Calls `MapRazorComponents<TRoot>` for the views root |
| `TypeKeys` (Kernels, `Serialization/`) | `GetProperty` | Reads the static `Group` and `Name` of each request for its keys |
| `Serializer` (Kernels, `Serialization/`) | `MakeGenericType`, `Activator.CreateInstance` | Makes a `Converter<T>` for a type with no registered converter |
| `SerializerJson` (Kernels, `Serialization/`) | `GetConstructors`, `MakeGenericType`, `Activator.CreateInstance` | Finds a missing value of the one constructor of a type, and makes the JSON converter of an enum type |
| `ConverterBridge` (Kernels, `Serialization/`) | `MakeGenericType`, `Activator.CreateInstance` | Makes the JSON converter of a type that has a custom converter |
| `CommandLine` (Hosts.Console) | `GetConstructors`, `Invoke` | Binds the command-line values to the constructor of the request |
| `VsaUnitTest` (Testing.Unit) | `LoadedTypes.Of`, `ClosedBase.Of` | Finds the handler of a command. A request goes through the `LocalHost` of the test app |
| `AppLoader` (engine console entry) | `AssemblyLoadContext`, `Activator`, `GetProperty` | Creates the one definition type: the app class (then reads its definition) or the definition |
| `CodeRule` (engine core, CodeCheck) | `GetTypes`, `Activator`, `GetMethod` | Finds the code rule classes in the engine assembly, also in the compiler |

The table does not list the uses that only read metadata, for example `IsAssignableFrom`, `GetInterfaces` and `GetGenericArguments`.

### Checks

The checks read the registered types. They do not find types.

| Check | Rule |
|---|---|
| Commands | One handler for each command |
| Requests | One handler for each request |

## The HTTP API

`WebHost` maps one catch-all route with ASP.NET Core minimal APIs (`MapMethods`), for GET, POST and DELETE. The `Effect` of the request selects its method, and a wrong method gives 405 with the `Allow` header, before the bind. The pattern is `RoutePattern`, by default `/api/{**name}`, and a web host can override it. The rest of the path is the key of the request, and the values come from the query and the JSON body. A JSON `null` for a value type that is not `Nullable<T>` gives `value.not_valid`. Route filters by method can come later.

| Step | Source |
|---|---|
| Read the values | The JSON body (`POST`), then the query. A body value wins over a query value with the same key |
| Run the handler | `serializer.FromJson<IRequest>`, then a publish on the bus of the scope of the HTTP request |
| Success | 200 with the response as JSON |
| Error of the handler | A problem response: 404 if the code ends with `.not_found`, else 400 |
| Value that does not bind | A problem response, 400, title `value.not_valid` |

Each hub step runs for each HTTP request.

If the app has one `ViewsRoot`, `WebHost` adds `AddRazorComponents().AddInteractiveServerComponents()` and maps `MapRazorComponents<TRoot>()` (#204). `Umpire.Vsa.Views` has only the presenter components (`PresenterWatcher`, `PresenterComponent<T>`).

## Projects

```
src/framework/Kernel/                      Umpire.Kernels
  App/                                 App, App<TKernel>, AppBuilder<TApp>, Composer, ICompositionStep, IAppEntry<TKernel>, IApp, AppStop
  Definition/                          Umpire.Kernels.Definition: Definition<TKernel>, PackDefinition, the records Core, Module, Pack
    Paths/                             internal: PathText, FolderWalk, IgnoredFolders (Umpire.IO); CompilerNames (Umpire.Utility); RootConfig, StateLayout, StatePaths, FactsPaths (Umpire.Config)
  Core.cs                              Core, the installer of the core services
  Kernels/                             Kernel, the core step (AutoRegistration), OpenDescriptors
  Serialization/                       ISerializer, Serialized, Converter<TBase>, RequestConverter, IFormat, JsonFormat, TypeKeys
  Hosts/                               AppHost, LocalHost
  Modules/                             Module, Module<TSettings>, ModuleSettings, ISettingsProvider, UmpireConfigSettings
  Services/                            ServiceCollectionExtensions: Replace<TService, TImplementation>
  Scan/                                AppTypes, ModuleRoot, ServiceImplementation, ConstraintTypeArguments, MarkedTypes, OpenGenerics
  Markers/                             namespace Umpire.Markers: AutoRegister, AutoClose
  Utility/                             Umpire.Utility: LoadedTypes, ClosedBase
  Messages/                            Umpire.Messages.Handlers: PipelineBuilder, Pipeline, Pipelines, MessageHub, HubStep, InlineRunner, Validator, Before, After, AddPipeline
src/architecture/                          Umpire.Architecture: Definition
src/framework/Components/Messages/
  Contracts/                           IMessage, Envelope, Result, Error, Effect
src/framework/Components/Binding/          Umpire.Binding: IBinder, IBindable<T>, IFactory<T>, IFactory<TArg, T>, AddFactory, AddBinding
src/packs/Vsa/
  Definition/                          Umpire.Vsa.Definition: VsaDefinition, the VSA layers, Feature and Plugin
  Kernel/
    VsaKernel.cs                       Umpire.Vsa.Composition: VsaKernel
    Contracts/, Domain/, Infrastructure/   the bases of these layers
    Handlers/Events/                   AddEventHandlers, InProcessEventPublisher
    Handlers/Commands/                 AddCommandHandlers, InProcessCommandSender
    Handlers/Requests/                 RequestHandler, AddRequestHandlers
    Presenters/                        AddPresenters
    Views/                             PresenterWatcher, PresenterComponent<T>
    Composition/                       Umpire.Vsa.Composition: LocalRequests, Plugin, Plugin<TSettings>
src/framework/Hosts/
  Web/                                 Umpire.Hosts.Web: WebHost (an AppHost), ViewsRoot, the HTTP API, the request binder
  Console/                             Umpire.Hosts.Console: ConsoleHost (an AppHost), the command-line binder
```

```mermaid
flowchart BT
    Kernel["Umpire.Kernels"] --> Contracts["Umpire.Messages.Contracts"]
    Kernel --> Config["Umpire.Config"]
    Web["Umpire.Hosts.Web"] --> Kernel
    Console["Umpire.Hosts.Console"] --> Kernel
    Composition["Umpire.Vsa.Composition"] --> Kernel
    Composition --> Layers["Umpire.Vsa layers"]
    VsaDefinition["Umpire.Vsa"] --> Composition
    VsaDefinition --> KernelDefinition["Umpire.Kernels.Definition"]
    KernelDefinition --> Kernel
    KernelDefinition --> Definition["Umpire.Architecture"]
    VsaDefinition --> Definition
```

- The kernel knows no layer. `VsaKernel.Configure` calls each layer registration by a direct call, in a fixed order. To add a kind of registration, write a public `Add<Name>(this IServiceCollection services, AppTypes types)` extension in the project of its layer, and call it in `VsaKernel.Configure`.
- No host knows VSA. The hosts read only the serializer and `IRequest`.
- `Umpire.Kernels` does not reference `Microsoft.Extensions.Hosting`. Only `Umpire.Hosts.Web` uses a .NET Generic Host, inside `WebApplication`.
- `Umpire.Vsa` references `Umpire.Vsa.Composition`, because its definition counts the `Plugin` classes with `HasTypes`, and `VsaDefinition` names `VsaKernel`. `Umpire.Vsa.Composition` does not reference `Umpire.Vsa`.

## The container

Module code and the layer registrations use two shared interfaces from .NET:

| Interface | Job | Package |
|---|---|---|
| `IServiceCollection` | Registration: a list of `ServiceDescriptor` | `Microsoft.Extensions.DependencyInjection.Abstractions` |
| `IServiceProvider` | Resolution: `GetService(Type)` | `System` |

`AppHost.Build` builds the Microsoft container. An app with its own container calls `Compose`, then builds its container. Other containers read `IServiceCollection` too:

| Container | Reads `IServiceCollection` |
|---|---|
| Autofac | `builder.Populate(services)` (`Autofac.Extensions.DependencyInjection`) |
| DryIoc, Lamar, SimpleInjector | Their own integration packages |
| VContainer | No support. The app routes to the Microsoft container |

An app with a container that cannot read `IServiceCollection` builds the Microsoft container from `Compose`, then routes to it: for each service type, its container gets a registration that resolves the service from the Microsoft container. So the services keep the Microsoft semantics. A copy of each `ServiceDescriptor` often does not work, because the app registers several instances of one type and reads them as a list (`AddPipeline`).

## Factories and the binder

A factory makes objects that the container cannot make, for example Unity objects from a prefab. The binder gives an object that the container did not make the service that it needs, for example a scoped presenter. Only the composition root, the factories and the binder resolve services. The made objects and the bound objects do not get `IServiceProvider`.

The package `Umpire.Binding` (`src/framework/Components/Binding/`) holds the factories and the binder. It needs only the DI abstractions, not the kernel. Only a host that binds objects references it, for example the Unity host. The core `Umpire` has no factory and no binder.

| Type | Use |
|---|---|
| `IFactory<T>` | `T Create()` |
| `IFactory<TArg, T>` | `T Create(TArg arg)`. For more values, give one record as the argument |
| `IBindable<T>` | An object that binds to one `T`: `void Bind(T target)` |
| `IBinder` | `Bind(target)`: `T` from the factory of `T`, else from the scope of the binder. `Bind(target, arg)`: `T` from the factory of `T` with an argument. An object that is not `IBindable<T>` stays as it is |
| `services.AddFactory<T>()` | A factory that resolves `T`. If `T` has no registration, `T` is transient |
| `services.AddFactory<T>(create)`, `AddFactory<TArg, T>(create)` | A factory: a function of the provider (and of the argument) |
| `services.AddFactory<T, TService>(create)` | A factory: a function of one service |
| `services.AddFactory<T, TFactory>()` | A factory class. Register it as a singleton or scoped first to keep one instance, for example a pool |
| `services.AddBinding()` | `IBinder` (transient). Each `AddFactory` call adds it too |

```csharp
services.AddFactory<CounterLabel, CounterPresenter>(presenter => {
    var label = Object.Instantiate(labelPrefab);
    label.Bind(presenter);
    return label;
});
```

A factory resolves its service on each `Create`, from the scope that resolved the factory. Each factory binds its product if the product is `IBindable<T>`. The first registration of a type wins. A disposable transient product stops the start, because the scope keeps each disposable transient until it ends. A factory knows no view and no presenter: views, enemies and other objects use the same factories.

The binder that a scope resolves gives the services of that scope. A `LocalHost` app has one app scope, and `SendAsync` and the events use it. A host subclass reads it from the protected `AppScope` (null before the start and after `Dispose`), and resolves the binder there one time:

```csharp
sealed class ShellHost : LocalHost {
    public IBinder? Binder { get; private set; }

    protected override void Configure(IServiceCollection services, AppTypes types) {
        base.Configure(services, types);
        services.AddBinding();
    }

    protected override void Start(IServiceProvider services, AppStop stop) {
        base.Start(services, stop);
        Binder = AppScope!.GetRequiredService<IBinder>();
    }
}
```

A binder of the root provider or of a second scope gives other instances of the scoped services. `SendAsync` and the events do not see them. The binder finds `T` with reflection one time for each type, and the registry holds a function from each generic `AddFactory` call, so it calls no `MakeGenericType` and no `MakeGenericMethod`.

## Module settings

```text
module.Install(services, settings)                 public, from Composer.Compose
└─ settings.Use<TSettings>(services, this, Validate)
   ├─ providers[0].Get<TSettings>(module) → null
   ├─ providers[1].Get<TSettings>(module) → TSettings   the first answer wins
   ├─ no answer → new TSettings()
   ├─ Validate errors → InvalidOperationException, all errors in one message
   └─ services.AddSingleton(settings)
→ Configure(services, settings)
```

The entry gives the providers with `WithSettings(providers)`. With no call, or with no providers, the default is `[new UmpireConfigSettings(UmpireConfig.In(AppContext.BaseDirectory))]`: the table with the module name in the `.umpireconfig` file of the output folder, for example `[Notebook]`. `In` reads only that folder, not the folders above it. The name of a module is the last part of its namespace. The build files of the package `Umpire` copy `.umpireconfig` to the output folder. With no file or no base folder, `In` gives `UmpireConfig.Empty`, and the next provider answers. The table name and the property names match with no case. The serializer binds the table with `TomlFormat`. A value that does not fit stops the start with the table name, the file and the key. To add a provider in front, give the default again: `WithSettings(new MyProvider(), new UmpireConfigSettings(UmpireConfig.In(AppContext.BaseDirectory)))`. An app with no settings gives `WithSettings(new NoSettings())`: each module gets `new TSettings()`, for example the tool and the analyzer entry of the engine. `ModuleSettings.Get<TSettings>(module)` reads the settings with no registration.

The `umpire.*` tables are config sections. A section type implements `IUmpireOptions`, and its `Key` is a `ConfigKey` row with the table name. `config.Get<T>()` binds the section with the serializer and `TomlFormat`. The keys are snake case: `no_handler` binds `NoHandler`. With no table, `Get<T>()` gives `new T()`. `UmpireConfig.In` and `UmpireConfig.Find` parse each file one time, and parse it again only when its write time changes. A file that is gone leaves the cache. `ConfigKeys.Messages` is the row of `umpire.messages`, and `RootConfig.Paths` is the row of `umpire.paths`.

```toml
[Notebook]
MaxNotes = 50
Limits.MaxLines = 80
Modes = { easy = 1, hard = 5 }
```

`UmpireConfigSettings` binds the table with reflection: each public property with a public setter gets the key with its name. The property types are `string`, `bool`, the number types, an enum (a string value), a nullable of these, a struct, a class with a public constructor that has no parameters, an array or a list, and a dictionary with string keys. A `float`, `double` or `decimal` property takes a float or an integer, and an integer property takes only an integer. A key with no property is skipped. For no reflection, add your own `ISettingsProvider` in front of the default. A direct call of `Configure(services)` on a settings module does nothing. Settings have no `IOptions<TSettings>` and no reload, so each container gets the same behavior.

## What each host gives

| Service | `WebHost` | `ConsoleHost` | `AppHost` |
|---|---|---|---|
| `IBus` | In process, the context of the circuit in a view scope | In process | In process |
| `ILogger<T>` | Yes, ASP.NET Core providers | Yes, the null logger | Yes, the null logger. A host adds a logger in `Configure`, or an entry in `WithServices` |
| `HostArguments` | `args` (`--key value`, `--Section:Key=Value`) | `args` from the first option (`--key value`) | `args` (`--key value`, `--Section:Key=Value`) |
| `IConfiguration` | `appsettings.json`, environment, `args` (ASP.NET Core) | None | None |
| `IHostedService` start | Yes, inside `WebApplication` | No | No |

## Portable target

`Umpire.Kernels`, `Umpire.Vsa.Composition`, `Umpire.Architecture`, `Umpire.Kernels.Definition`, `Umpire.Vsa` and all definition layers are portable layers: their project files target `netstandard2.0` only (one build, #301). The transports (Umpire.Hosts.Web, Umpire.Vsa.Views) need ASP.NET Core, and they build for `net9.0` only: Umpire.Hosts.Web calls `MapStaticAssets` (ASP.NET Core 9), and Umpire.Vsa.Views is in the same bundle, `Umpire.Web`. Each package targets the lowest framework that its code needs: see "Runtime targets" in `docs/requirements.md`. The limits of the `netstandard2.0` hosts (for example Unity) and their tests are in `docs/unity.md`.

A host package (for example vsa-unity) gives its own host, which derives `AppHost` and overrides `Configure`, for example to add an `ILoggerFactory` of its platform. Its launcher runs the chain and keeps the app, then calls `app.Stop()`. `Run()` keeps the `SynchronizationContext` of its caller (the Unity main thread), so `AppStop.Request` from any thread stops the app on that thread:

```csharp
public sealed class GameHost(string[] args) : AppHost(args) {
    protected override void Configure(IServiceCollection services, AppTypes types) {
        services.AddSingleton<ILoggerFactory>(new GameLoggerFactory());
    }
}

app = AppBuilder<GameApp>.WithHost(new GameHost([])).Run();
```

An app that owns its container composes the services with the `Composer` and builds the container itself:

```csharp
var types = new AppTypes(appAssembly: typeof(GameApp).Assembly);
var settings = new UmpireConfigSettings(UmpireConfig.In(AppContext.BaseDirectory));
new Composer(new VsaKernel(), types, HostArguments.Read(args), [settings]).Then(new GameObjectsStep()).Compose(collection);
```

A bridge to another container (fallback or side by side) gets the provider in the host: `Start(services, stop)` of a custom host. The app class can also read its `protected internal` property `Services`. Other code uses a transport, for example `host.Send(request)` of `LocalHost`.

## Non-goals

- No VSA container interface. Reason: `IServiceCollection` and `IServiceProvider` are already container-neutral, and most containers read them.
- No kernel scan. Reason: the pack names its kernel, so a kernel of another architecture in the bin folder does nothing.
- No `IHost` in Umpire.Kernels. Reason: only the web platform needs it, and Unity must not vendor the Hosting DLLs.
- No install point on `App`. Reason: the app class is the lifecycle. The builder links (`WithServices`, `WithStep`) are the root install.
- No second terminal method on `AppBuilder<TApp>` (`Build`, `RunAsync`). Reason: one chain has one end, and `await app` gives the exit code.
- No restart of an app object. Reason: a new chain gives a clean composition and no run generations.
- No operation for a command. Reason: a command is the message between features. A request is the message from outside.
- No VContainer bridge in the framework. Reason: only a Unity app with VContainer needs it, so the app keeps it. Use the router, not a copy of the registrations.
- No Unity code in this repository (`UnityHost`, `UnityLogProvider`, a view base). Reason: it needs `UnityEngine`. The UPM package (repo `vsa-unity`) keeps it.
- No view injector and no scene scan. Reason: a factory gives each object its services, and a Unity app often has its own container for scene objects.
- No middleware hook on the web host. Reason: no app needs one. Add it when an app needs authentication or CORS before the routes.

## Open questions

- Remote bus: an `IBus` over HTTP, for a view or a Unity client in another process. It can use the same routes as the HTTP API.
- Other type sources: a source generator or a hand list, behind one source interface that an app can replace (#138). The build files of the package `Umpire` know the module projects at build time, so it can write the list in the host assembly.
- The pack: keep it as a join of architecture, kernel and host, or replace it at the app level (#198).
- The copy of the base `Build` in `ConsoleHost` (#203).
