# Research: Aspire and Umpire

Status: research, 2026-11-28. No code change.

## Summary

| Question | Answer |
|---|---|
| What is Aspire now? | A tool set to define, run, observe and deploy an app of many processes. The current version is 17.0.0 (2026-11-17). The name is "Aspire", not ".NET Aspire", since version 13 (2025-11-11) |
| Does it fit Umpire? | Yes for development and telemetry of .NET hosts. No for Unity and for the portable `netstandard2.0` code |
| What to use now | OpenTelemetry names in the kernel (an `ActivitySource` and a `Meter` in the hub), with no Aspire package |
| What to use later | An optional package `Umpire.Aspire` (service defaults for `WebHost` and `ConsoleHost`), and a sample AppHost for Notes and the engine |
| What never | An Aspire dependency in `Umpire.dll`, `Umpire.Vsa.dll`, the definition code or the templates by default |

## Terms

| Term | Meaning in this document |
|---|---|
| Aspire AppHost | The Aspire project (or file) that defines the resources of a distributed app and runs them in development. Aspire code |
| Umpire host | `AppHost` and its subclasses (`WebHost`, `ConsoleHost`, `LocalHost`). The platform of one Umpire app in one process. Umpire code |
| Resource | One thing in the Aspire architecture: a project, an executable, a container, a database, a parameter |
| Service defaults | A shared project that adds OpenTelemetry, health checks, service discovery and HTTP resilience to a .NET service |
| OTLP | The OpenTelemetry protocol. The dashboard receives traces, metrics and logs with it |

## Sources

All sources were read on 2026-11-28. "Not verified" marks a fact that this research did not read on a page.

| Id | Source | Date of the page |
|---|---|---|
| S1 | https://aspire.dev/support/ (the old URL https://dotnet.microsoft.com/en-us/platform/support/policy/aspire redirects there) | 2026-11-17 |
| S2 | https://aspire.dev/ | 2026-11-17 |
| S3 | https://aspire.dev/whats-new/aspire-17/ | 2026-11-17 |
| S4 | https://github.com/microsoft/aspire/releases/tag/v17.0.0 | 2026-11-18 |
| S5 | https://aspire.dev/whats-new/aspire-13-6/ | 2026-09-29 |
| S6 | https://aspire.dev/get-started/prerequisites/ | 2026-11-17 |
| S7 | https://aspire.dev/get-started/csharp-service-defaults/ | read 2026-11-28 |
| S8 | https://aspire.dev/fundamentals/service-discovery/ | read 2026-11-28 |
| S9 | https://aspire.dev/dashboard/standalone/ | read 2026-11-28 |
| S10 | https://aspire.dev/integrations/gallery/ (only the first part read in full) | read 2026-11-28 |
| S11 | https://aspire.dev/reference/cli/overview/ | read 2026-11-28 |
| S12 | https://aspire.dev/deployment/deploy-with-aspire/ | read 2026-11-28 |
| S13 | https://aspire.dev/get-started/app-host/, https://aspire.dev/app-host/executable-resources/, https://aspire.dev/integrations/dotnet/csharp-file-based-apps/ | read 2026-11-28 |
| S14 | https://aspire.dev/integrations/databases/sqlite/sqlite-get-started/ | read 2026-11-28 |
| S15 | Visual Studio Magazine, "Microsoft Releases Aspire 13, Dropping the .NET Part" (2025-11-12); InfoQ, Aspire 13.5 (2026-08) and 13.6 (2026-10) | as named |

## 1. What Aspire is now

### Versions

| Version | Released | Main change | Source |
|---|---|---|---|
| 8.0 | 2024-05-21 | First stable version (".NET Aspire") | S1 |
| 9.0 | 2024-11-12 | | S1 |
| 13.0 | 2025-11-11 | The name changes to "Aspire". Python and JavaScript apps are first-class. `aspire do` pipelines. `aspire init` | S1, S15 |
| 13.1 | 2025-12-17 | Tools for AI agents (`aspire agent init`, MCP) | S1, S15 |
| 13.4 | 2026-06-01 | TypeScript AppHost GA, `aspire ls` | S1, S15 |
| 13.5 | 2026-08-18 | Terminals in the AppHost, a shared interaction service | S1, S15 |
| 13.6 | 2026-09-29 | Dashboard telemetry in SQLite, run history (up to 10 runs), the standalone dashboard is Native AOT | S1, S5 |
| 17.0 | 2026-11-17 | Minimum .NET is .NET 10. New dashboard home page. Kubernetes deployment is stable. Go AppHosts (preview). `AddProject` and `AddCSharpApp` are deprecated: use `AddDotnetProject` | S1, S3, S4 |

- Support rule (S1): "At any time, only the latest release of Aspire is supported by Microsoft." The support of 13.6 ended on 2026-11-18. A version has support for about one to three months.
- The jump from 13 to 17 has no explanation on the pages that this research read. Not verified.
- The repository is `microsoft/aspire` (MIT license). This research did not check the move from `dotnet/aspire`.

### Parts

| Part | What it does | Facts | Source |
|---|---|---|---|
| AppHost | Defines the resources in code (C#, TypeScript, preview Go) and runs them in development | `AddDotnetProject(name, path)` takes a `.cs` file, a `.csproj` or a folder. `AddExecutable(name, command, workingDir, args)` runs any process. `WithReference` gives connection strings and service discovery values. `WaitFor` waits for a healthy resource | S3, S13 |
| Service defaults | One extension method, `builder.AddServiceDefaults()` | OpenTelemetry (traces, metrics, logs), health checks (`/health`, `/alive` in Development only), service discovery, resilience for each `HttpClient`. The template targets `net10.0` and references `Microsoft.AspNetCore.App`. The docs give a custom class library for workers. No `netstandard2.0` form. The OTLP export starts only if `OTEL_EXPORTER_OTLP_ENDPOINT` is set | S7 |
| Service discovery | A service calls `https+http://catalog`. The AppHost gives the address in variables, for example `services__catalog__https__0` | The values come only from `WithReference`. A `Services` section in configuration also works. A process outside the AppHost is not named in the docs: it can give the same configuration by hand (inferred, not verified) | S8 |
| Dashboard | Shows resources, console logs, traces, metrics and structured logs | Standalone: `aspire dashboard run` with no container (UI `18888`, OTLP gRPC `4317`, OTLP HTTP `4318`), or the image `mcr.microsoft.com/aspire/dashboard`. Any process with an OpenTelemetry SDK can send OTLP to it. Standalone mode has no start or stop of resources | S5, S9 |
| Integrations | A hosting package (the resource in the AppHost) and a client package (the connection in the service) | Official hosting: PostgreSQL, Redis, SQL Server, NATS, RabbitMQ, Kafka. SQLite is in the Community Toolkit (`CommunityToolkit.Aspire.Hosting.Sqlite`, client `CommunityToolkit.Aspire.Microsoft.Data.Sqlite`), with no container. The client package names of NATS and RabbitMQ are not verified | S10, S14 |
| Deployment | `aspire publish` (writes artifacts), `aspire deploy` (applies them), `aspire do <step>`, `aspire destroy` | Targets: Docker Compose, Kubernetes (Helm charts, Helm 4 or later), Azure (Container Apps, AKS, App Service). This research did not find `azd` on the pages it read | S4, S12 |
| CLI | `aspire` | `new`, `init`, `run`, `start`, `stop`, `ps`, `add`, `update`, `publish`, `deploy`, `do`, `destroy`, `resource`, `logs`, `otel`, `doctor`, `secret`, `mcp`, `agent mcp`, `dashboard run`. Install: `curl -sSL https://aspire.dev/install.sh \| bash`. The binary form (a dotnet tool or a native file) is not verified | S2, S11 |

### Requirements

| Item | Requirement | Source |
|---|---|---|
| .NET SDK | .NET 10 SDK for a C# AppHost. The services can target .NET 8 or later | S3, S6 |
| Container runtime | Docker Desktop (recommended), Podman (`ASPIRE_CONTAINER_RUNTIME=podman`), WSLc. Only for "local container support". The page does not say if an app with no container needs one. Not verified | S6 |
| IDE | Not required. VS Code with the Aspire extension is recommended. Visual Studio and Rider are supported | S6 |
| Other runtimes | Node.js 20.19+, 22.13+ or 24+ for a TypeScript AppHost. Go 1.26+ for a Go AppHost | S3, S6 |

## 2. Where Aspire fits Umpire

```text
                    Aspire AppHost (development only, net10.0)
                    ├─ notes-web    AddDotnetProject  ──▶ WebHost      ─┐
                    ├─ notes-cli    AddDotnetProject  ──▶ ConsoleHost   ├─ OTLP ──▶ dashboard
                    │                (explicit start)                    │          (traces of the hub,
                    ├─ world        AddDotnetProject  ──▶ state owner  ─┘           the pipelines, the jobs)
                    ├─ store        SQLite file or Postgres container
                    └─ notify       NATS or Redis container (later)

Unity Editor or player ── not a resource. It can send OTLP to the dashboard (not verified in Unity)
```

| Point | Fit | Detail | Opinion |
|---|---|---|---|
| (a) Orchestrate several Umpire apps in development | Good | Each Umpire app is a normal .NET project, so `AddDotnetProject` runs it. A CLI app can be a resource with an explicit start, or an `AddExecutable`. The state owner of `notifications.md` is one more project. Each app keeps its own Umpire host: Aspire starts processes, it does not compose them | Use it as a sample, not as a requirement |
| (b) Service discovery for a CLI to find a running app | Weak | Aspire discovery is for processes that the AppHost starts, and it gives HTTP addresses. A CLI that a user starts in a terminal gets no values. A resident process (`start-cost.md`) needs its own discovery: a file in the state folder, a named pipe or a Unix socket with a known name. Aspire can give that name as one variable to its resources | Do not use Aspire discovery as the Umpire discovery. Give one setting (for example `umpire.host.endpoint`) that Aspire or a person sets |
| (c) Dashboard for the engine and the app | Very good | The dashboard reads OTLP from any process. Umpire needs only `ActivitySource` and `Meter` names. `System.Diagnostics.DiagnosticSource` has a `netstandard2.0` build (from memory, not verified for the current version). The hub, each pipeline, each job and each operation can be one span. `aspire dashboard run` works with no AppHost and no container | Start here. It is the largest gain with the smallest cost |
| (d) Integrations for the notification transport and the store | Partial | Aspire starts Redis, NATS and Postgres containers and gives their connection strings. The first adapter of `notifications.md` is SQLite with polling. SQLite in Aspire is a Community Toolkit package with no container. Aspire does not give the Umpire port (`INotificationStore`). It only starts the server for an adapter | Use it later, for the Postgres or NATS adapter tests and samples |
| (e) The "host" term | Conflict | Aspire "AppHost" is an orchestrator of many processes. Umpire `AppHost` is the platform of one app in one process. Same word, different level. A reader of a sample with both can mix them | Keep the Umpire names. In docs, always write "Aspire AppHost" for the Aspire part. Do not name an Umpire type `AspireHost`. See the open questions |
| (f) An Umpire definition or the engine and the Aspire architecture | Possible, later | The engine knows the blocks (`block.json`) and the apps of a repository. Two forms: (1) generate: an `umpire` command writes a first Aspire AppHost file from the apps that the engine finds. (2) check: a rule reads the resource graph (Aspire 17 can export it to Mermaid, S3) and checks it against the definition, for example "the CLI app references the store and not the web app". The engine never runs app code, and the Aspire AppHost is app code. So a check needs a file export of the graph, not a run | Generate first, as a scaffold command. A check across services waits for a real need |

### The trace shape

| Span | Source name | Attributes |
|---|---|---|
| One send of the hub | `Umpire.Messages` | `umpire.message.type`, `umpire.message.kind` (command, request, event), `umpire.result` (ok, error code) |
| One pipeline run | `Umpire.Messages` | The pipeline name, the handler type |
| One operation of a host | `Umpire.Hosts` | `umpire.operation.name` |
| One job of the engine | `Umpire.Engine` | The job word, the block, the mode |
| One operation of a job | `Umpire.Engine` | The operation name, the group, the count of findings |

## 3. Limits

| Limit | Detail | Effect on Umpire |
|---|---|---|
| Unity | Aspire cannot start a Unity Editor or player as a project. `AddExecutable` can start a player build, but with no Unity Editor control. The OpenTelemetry SDK in Unity (IL2CPP, gRPC) is not verified | No Aspire part in `vsa-unity`. The `ActivitySource` names in the kernel cost nothing when no listener is there, so they are safe in Unity |
| `netstandard2.0` | Service defaults and the Aspire client packages target modern .NET (`net10.0` template, S7) | Aspire code only in a .NET-only package. The portable layers use only `System.Diagnostics` types |
| A small app with no Docker | The dashboard runs with no container (`aspire dashboard run`). An AppHost with only projects and a SQLite file needs no container (S14), but the prerequisites page does not say this. Not verified | A small consumer can use the dashboard with no Docker. An AppHost stays optional |
| The cost to start | The AppHost is one more process, with the .NET 10 SDK. The OpenTelemetry SDK adds work at the start of each service. This research did not measure it | Do not add OpenTelemetry to `ConsoleHost` by default: a CLI call is 150 ms now (`start-cost.md`). Add it only when `OTEL_EXPORTER_OTLP_ENDPOINT` is set |
| .NET version | Aspire 17 needs .NET 10 for the AppHost. Umpire targets `netstandard2.0`, `net8.0` and `net9.0` | The Aspire AppHost of a sample targets `net10.0`. The Umpire apps keep their targets |
| Lock-in | The Aspire AppHost is development and deployment code, outside the app. OpenTelemetry is a vendor-neutral standard | Low, if Umpire depends only on OpenTelemetry names and Aspire stays in a sample or an optional package |
| API stability | Only the latest version has support (S1). 17.0 deprecated `AddProject` and `AddCSharpApp` (S4). A minor version comes each one to three months | An Umpire package on Aspire must follow each Aspire version. This is a maintenance cost. A sample costs less than a package |

## 4. Recommendation

| When | What | Why |
|---|---|---|
| Now | Add OpenTelemetry names to the kernel: one `ActivitySource` and one `Meter` for the hub (`Umpire.Messages`), and the same in the engine (`Umpire.Engine`). No new package | `System.Diagnostics` is in `netstandard2.0` (through the package `System.Diagnostics.DiagnosticSource`). No listener means near zero cost. It works with any OTLP backend, not only Aspire |
| Now | A doc page: "See the traces in the Aspire dashboard", with `aspire dashboard run` and the OpenTelemetry setup in a custom `WebHost.Configure` | No package to maintain |
| Later | A sample Aspire AppHost for Notes (web app, a CLI app, the SQLite store), outside the shipped packages, for example `samples/Notes.AspireHost/` | It tests the "one host for each app" design with real processes. It becomes the place to test the notification adapters (SQLite, then Postgres or NATS) |
| Later | An optional package `Umpire.Aspire` (`net10.0`): `AddUmpireDefaults()` for `WebHost` and `ConsoleHost`, with the Umpire source names, health checks for the hub, and the OTLP export only when the endpoint is set | Only if two or more consumers ask for it. The Aspire release rate makes a package costly |
| Later | `umpire add aspire`: writes a first Aspire AppHost file from the apps of the repository | Uses the block facts of the engine. Only after the sample works |
| Never | An Aspire reference in `Umpire.dll`, `Umpire.Vsa.dll`, the definition packages, `vsa-unity` or the default templates | Unity, `netstandard2.0`, and "a consumer project is a normal .NET project" |
| Never | Aspire service discovery as the way for a CLI to find a resident Umpire process | It only works for processes that an Aspire AppHost starts |

### The smallest first step

Step 1 is in the kernel. The hub starts one activity for each send. The core uses only `System.Diagnostics`, so it stays portable.

```csharp
namespace Umpire.Messages.Handlers;

using System.Diagnostics;
using System.Diagnostics.Metrics;

public static class UmpireTelemetry {
    public const string SourceName = "Umpire.Messages";
    internal static readonly ActivitySource Source = new(SourceName);
    internal static readonly Meter Meter = new(SourceName);
    internal static readonly Counter<long> Sends = Meter.CreateCounter<long>("umpire.messages.sends");
}

sealed class MessageHub(IServiceProvider services) : IMessageHub {
    public async Task<IMessageResult> SendAsync(object message, CancellationToken ct = default) {
        var type = message.GetType().Name;
        using var activity = UmpireTelemetry.Source.StartActivity(type);
        activity?.SetTag("umpire.message.type", type);
        var result = await services.GetRequiredService<Pipelines>().SendAsync(message, services, ct);
        activity?.SetTag("umpire.result", result.IsSuccess ? "ok" : result.Error?.Code);
        UmpireTelemetry.Sends.Add(1, new KeyValuePair<string, object?>("umpire.message.type", type));
        return result;
    }
}
```

`IsSuccess` and `Error` are members of `IMessageResult`. A `HubStep` cannot hold the activity, because `BeforeAsync` and `AfterAsync` are two calls, and `Activity.Current` does not flow back from an async call. So the activity is in the hub, not in a step.

Step 2 is in the app, with no Umpire package. A custom web host adds the OpenTelemetry SDK (the packages `OpenTelemetry.Extensions.Hosting` and `OpenTelemetry.Exporter.OpenTelemetryProtocol`):

```csharp
public sealed class NotesWebHost(string[] args) : WebHost(args) {
    protected override void Configure(IServiceCollection services, AppTypes types) {
        if (Environment.GetEnvironmentVariable("OTEL_EXPORTER_OTLP_ENDPOINT") is null) return;
        services.AddOpenTelemetry()
            .ConfigureResource(r => r.AddService("notes-web"))
            .WithTracing(t => t.AddSource(UmpireTelemetry.SourceName).AddAspNetCoreInstrumentation().AddOtlpExporter())
            .WithMetrics(m => m.AddMeter(UmpireTelemetry.SourceName).AddOtlpExporter());
    }
}
```

Run it with the standalone dashboard, with no Aspire AppHost and no container:

```bash
aspire dashboard run --allow-anonymous
OTEL_EXPORTER_OTLP_ENDPOINT=http://localhost:4317 dotnet run --project tests/Fixtures/Notes
```

Step 3 (later) is the sample Aspire AppHost, a file-based app (S13):

```csharp
#:sdk Aspire.AppHost.Sdk@17.0.0
#:package Aspire.Hosting.Dotnet@17.0.0

var builder = DistributedApplication.CreateBuilder(args);
var web = builder.AddDotnetProject("notes-web", "../tests/Fixtures/Notes/Notes.csproj");
builder.AddDotnetProject("notes-cli", "../samples/NotesCli/NotesCli.csproj")
    .WithReference(web)
    .WithExplicitStart();
builder.Build().Run();
```

The `#:sdk` line, the package name `Aspire.Hosting.Dotnet` and `WithExplicitStart` come from the 17.0 docs (S3, S13). 17.0 deprecates `Aspire.AppHost.Sdk` (S4), so check the current file-based form before the sample is written. Not verified.

## Open questions

| Question | Options | Opinion |
|---|---|---|
| Where do the `ActivitySource` names go? | A: the kernel hub only. B: the hub, each pipeline and each host. C: an optional component | B, in steps. The hub first (one span for each send), then a child span for each pipeline. The names are public API, so name them one time |
| Must `ConsoleHost` export telemetry? | A: never. B: only if `OTEL_EXPORTER_OTLP_ENDPOINT` is set. C: always | B, in an app host class or in `Umpire.Aspire`. Not in `ConsoleHost` itself: the core uses no OpenTelemetry SDK |
| The engine traces: the analyzer entry too? | A: the console entry only. B: both | A. The compiler process is not a good place for an exporter. The console entry (`jobs build`, `jobs check`) can export when the endpoint is set |
| A package `Umpire.Aspire` now? | A: now. B: after two consumers ask. C: never, docs only | B. Aspire has a new version each one to three months, and only the latest has support. Docs and a sample cost less |
| The term "host" | A: keep `AppHost` and write "Aspire AppHost" in docs. B: rename the Umpire `AppHost` (for example `AppPlatform`). C: rename only in docs | A. The Umpire `AppHost` is the base of each host and is in each consumer. A rename is a large break for a name conflict in docs only |
| How does a CLI find a resident app? | A: Aspire service discovery. B: a file in the state folder with the endpoint. C: a fixed pipe or socket name from the app name. D: a setting that Aspire or a person sets | B or C, with D as the override. It must work in Unity and with no Aspire. This belongs to the resident process design (#409), not to Aspire |
| Can the engine check an Aspire architecture? | A: no. B: generate only (`umpire add aspire`). C: generate and check a graph export | B later. C waits for a stable graph export form and a real rule across services |
| A sample folder for the Aspire AppHost | A: `samples/`. B: a consumer repository (`vsa-consumer-dotnet`). C: `tests/Fixtures/` | B. Aspire needs .NET 10 and its own release rate. The consumer repository already follows the published packages. A fixture here adds Aspire to the inner loop of this repository |
