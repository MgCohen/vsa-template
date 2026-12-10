# JS interop plugin

The JsInterop plugin calls a browser JS function from a message on the bus. A module publishes a `JsCommand<TResult>`, and the plugin calls the function with `IJSRuntime`. No module code uses `IJSRuntime`.

## Flow

```text
bus.Publish(new CopyText("note"))
  → ICommand<> pipeline (one handler, command hooks)
  → JsCommandHandler<Unit>            open handler, closed by the dispatch
  → IJSRuntime.InvokeVoidAsync("navigator.clipboard.writeText", "note")
```

## Parts

| Part | Folder | Ships in |
|---|---|---|
| `JsCommand<TResult>` and the native commands | `src/packs/Vsa/Plugins/JsInterop/Commands/` | `Umpire.Vsa.dll` (`netstandard2.0`) |
| `JsInteropPlugin` (the module class) | `src/packs/Vsa/Plugins/JsInterop/` | `Umpire.Web.dll` (`net9.0`) |
| `JsCommandHandler<TResult>` | `src/packs/Vsa/Plugins/JsInterop/Commands/` (`JsCommandHandler.cs`) | `Umpire.Web.dll` |

The contracts are portable, so a portable module can name a JS command. The handler needs ASP.NET Core, so it ships with the web host. The module scan finds `JsInteropPlugin` in `Umpire.Web.dll`, so a web app gets the plugin with no registration code.

## A JS command

A JS command is one record for each JS function. It gives the function name and the arguments:

```csharp
public sealed record CopyText(string Text) : JsCommand<Unit> {
    public override string Function => "navigator.clipboard.writeText";

    public override object?[] Arguments => [Text];
}
```

- `Function` is the identifier that `IJSRuntime` calls: a global function or a dotted path from `window`.
- `TResult` is the value of the function. `Unit` calls `InvokeVoidAsync`. Each other type calls `InvokeAsync<TResult>`.
- An app writes its own JS commands in the same form. The dispatch closes `JsCommandHandler<TResult>` for each one.

## Use from a view

A presenter does not publish a JS command. It publishes a request, and the handler of that request publishes the JS command:

```text
NotebookPresenter
  → bus.Publish(new CopyNoteRequest(id))
  → CopyNoteHandler                    request handler of the slice CopyNote
      → bus.Publish(new CopyText(note.Title))
      → JsCommandHandler<Unit>
```

```csharp
sealed class CopyNoteHandler(IRepository<Note, NoteId> notes, IBus bus)
    : RequestHandler<CopyNoteRequest, CopyNoteResponse> {
    public override async Task<Result<CopyNoteResponse>> HandleAsync(IEnvelope<CopyNoteRequest> envelope) {
        if (await notes.GetAsync(new NoteId(envelope.Message.Id), envelope.Cancellation) is not { } note) {
            return new Error("notes.not_found", "The note does not exist.");
        }
        var copied = await bus.Publish(new CopyText(note.Title), envelope.Cancellation);
        return copied.IsSuccess ? new CopyNoteResponse(note.Id.Value) : copied.Error!;
    }
}
```

- The presenter rules do not change: a presenter publishes requests only.
- `RequestConverter` maps only requests, so no JS command is an operation of `/api`.

## Native commands

| Command | JS function | Result |
|---|---|---|
| `CopyText(Text)` | `navigator.clipboard.writeText` | `Unit` |
| `OpenTab(Url)` | `open` (new tab, `noopener`) | `Unit` |
| `AskConfirm(Text)` | `confirm` | `bool` |
| `ReadLocal(Key)` | `localStorage.getItem` | `string?` |
| `WriteLocal(Key, Value)` | `localStorage.setItem` | `Unit` |

The plugin ships no JS file. Each native command calls a function of the browser.

## Errors

In an app with interactive views, each scope has an `IJSRuntime`, also the scope of an `/api` call or of a prerender. In such a scope, the call gives `js.not_ready`, not `js.no_runtime`.

| Case | Result |
|---|---|
| The JS function throws | Error `js.failed`, with the function name and the JS message |
| The circuit is closed, or the call times out | Error `js.failed` |
| The scope has no interactive render: a prerender, a static render or an `/api` call | Error `js.not_ready` |
| The app has no `IJSRuntime` service (no interactive views) | Error `js.no_runtime` |
| The app has no `Umpire.Web.dll` (console, `LocalHost`, Unity) | The "has no handler" error of the pipeline |

## Tests

`tests/Framework.Tests/JsInterop/JsCommandTests.cs` runs the plugin on a test web host with a fake `IJSRuntime`. A test of a module can register its own `IJSRuntime`, or its own handler of one JS command: the handler of the exact type is nearer, so it wins.

## Non-goals

- No JS call that needs the DOM after a render, for example a focus on a new element. Reason: the presenter does not know when the view renders. Such a call stays in a library component.
- No generator of JS commands from `.js` files. Reason: an app has few JS functions, and one record for each function is small.
