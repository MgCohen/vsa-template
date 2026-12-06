# ViewSpike

The model app of the view rules (issue #430). Each view, presenter and library component here has the target shape. The View Rules page lists the rules.

## Layout

```
ViewSpike/
  ViewSpike.csproj            the app (root project)
  App/
    ViewSpikeApp.cs, Program.cs
    Features/
      Notebook/               list, create, delete, pin, copy (JS command)
      Settings/               select, checkbox, text area, tabs, navigation
      Usage/                  meter
        <Module>Module.cs, Domain/, Infrastructure/, Slices/, Presenters/
    Tests/                    presenter unit tests
  Views/
    _Imports.razor            @inherits View
    App.razor                 the HTML root
    Layout/MainLayout         PageLayout
    Pages/                    one PresenterPage<T> for each page
    Panels/                   PresenterComponent<T>, or View for a row
  Kit/                        the future framework types (not in the VSA kernel yet)
    Presenters/               Presenter, Op, ItemAction, Aria, Choice, INavigator
    Views/                    View, LibraryView, PresenterWatcher, PresenterComponent<T>,
                              PresenterPage<T>, PageLayout, ViewRouter<T>, WebNavigator, WithViewKit()
  Library/                    library components (LibraryView)
                              Button, OpButton, OpError, IconButton, IconLink, TextField, TextArea,
                              Checkbox, Select, UsageBar, FocusOn, Tabs, Tab
  wwwroot/tokens.css          the design tokens
```

Each view and each component has three files: markup in `.razor`, code in `.razor.cs`, style in `.razor.css`. No file has `@code`.

## Flow of one action

```
OpButton (Op = Presenter.Create, Submit)
  -> form @onsubmit = Presenter.CreateAsync
    -> Presenter.Run(request, apply)       busy on, Changed
      -> bus.Publish(request)
      -> apply(response)                    the presenter state changes
      -> busy off, error set, Changed       the views render the new state
```

A row action is an `ItemAction`: its own `Op` and the call that runs it. Each row has its own busy state and its own error.

## Flow of a JS command

```
IconButton (Op = Note.Copy.Op)
  -> NotebookPresenter.CopyAsync(id)
    -> Presenter.Run(new CopyNoteRequest(id))
      -> CopyNoteHandler                     request handler of the slice CopyNote
        -> bus.Publish(new CopyText(text))   JsInterop plugin
          -> IJSRuntime: navigator.clipboard.writeText
```

A presenter publishes requests only. The slice handler publishes the JS command. See `docs/js-interop.md`.

## How a view gets its presenter

`PresenterPage<T>` (a routable page) and `PresenterComponent<T>` (a panel in a page) both inject `T`. A presenter is scoped, so each view of one circuit gets the same instance. No view passes a presenter to another view. A panel has no parameters, so Blazor does not render it again when its page renders. Each view renders only when its own presenter changes: one create action gives one render of `NotesPage`, `NoteForm`, `NoteList` and the new `NoteRow`.

A page loads its data in `Presenter.OnShownAsync`. `PresenterWatcher` calls it after the first interactive render, when the watcher count goes from 0 to 1.

## Checks

| Check | Result |
|---|---|
| Build with the analyzers | No new finding. CA1812 (handlers) and CA2000 (`Program.cs`) also occur in Notes |
| Presenter tests | 11 of 11 pass |
| Rule script (text form of the `UMP0103xx` rules) | 0 findings. The same script gives 19 findings on Notes |
| Engine check (`-p:UmpireCheck=true`) | No finding in `App/` and `Views/`. `UMP020202` for each type in `Kit/` and `Library/` |
| Browser | Load on first view, create, field error, delete, copy, pin, tabs, save with navigation, meter |

## Gaps to close before the analyzers

Framework:
1. `ViewsRoot` must inherit `View`. `WebHost` finds only the Umpire `ViewsRoot`, so `App.razor` keeps it.
2. The decision name `LayoutView` is also a Blazor component. The spike uses `PageLayout`.
3. The Umpire `Presenter` needs `OpOf`, `Run(message, apply)`, the busy guard and `OnShownAsync`. It has no protected `RaiseChanged`.
4. `Run` must apply the result before the last `Changed`. Else the first load does not render. The old Op spike had this bug.
5. `Presenter`, `Op`, `Aria`, `Choice` and `INavigator` must go to the portable `Umpire.Vsa.Presenters`. The spike keeps them in one Razor project.
6. A test needs a public way to show a presenter. The spike uses `InternalsVisibleTo`.
7. The engine has no kind for a library block, so `Kit/` and `Library/` give `UMP020202`. The engine also sees the Razor type `TypeInference`.
8. CA1812 on handlers and CA2000 on `Program.cs` occur in each app.

Design questions:
1. Done: each view injects its presenter, so one action gives one render for each view.
2. `FocusOnNavigate("h1")` sets the focus on each page load. `FocusOn` has no correct case in the spike now. A dialog is a candidate.
3. `NavLink` sets a dynamic class, and that breaks `UMP010329`. A library `NavItem` with `aria-current` is necessary.
4. `Tabs` has no arrow keys and no roving `tabindex`.
5. `TextField`, `TextArea` and `Select` have the same field CSS. A `Field` component removes the copy.

Rule text:
1. `UMP010341`: list the free keywords (`transparent`, `currentColor`, `inherit`).
2. `UMP010344`: `calc(var(--value) * 1%)` is free.
3. `UMP010327`: examine `Button` and `OpButton` with child content, not only literal text.
4. `UMP010332`: `form` is an interactive element.
5. `UMP010309`: define "presenter type". `Op` is in the presenters namespace but is not a presenter.
6. No case in the spike: `UMP010311`, `UMP010348`, an `img` with `alt`.
