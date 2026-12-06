namespace ViewSpike.Features.Notebook.Presenters;

using Umpire.Messages.Contracts;
using Umpire.Vsa.Handlers.Events;
using Umpire.Vsa.Presenters;
using ViewSpike.Features.Notebook.Slices.CopyNote;
using ViewSpike.Features.Notebook.Slices.CreateNote;
using ViewSpike.Features.Notebook.Slices.DeleteNote;
using ViewSpike.Features.Notebook.Slices.ListNotes;

public sealed class NotebookPresenter(IBus bus)
    : Presenter(bus), IIntegrationEventHandler<NoteCreated>, IIntegrationEventHandler<NoteDeleted> {
    bool loaded;

    public NoteDraft Draft { get; private set; } = new();
    public IReadOnlyList<NoteItem> Notes { get; private set; } = [];
    public Op Load => OpOf(nameof(LoadAsync));
    public Op Create => OpOf(nameof(CreateAsync));
    public bool ShowEmpty => loaded && Notes.Count == 0;
    public string? TitleError => Create.Error;

    public Task CreateAsync() => Run(new CreateNoteRequest(Draft.Title, Draft.Body, Draft.Pinned), _ => Draft = new());

    public Task<Result<Unit>> HandleAsync(IEnvelope<NoteCreated> envelope) {
        var created = envelope.Message;
        var item = Item(created.NoteId, created.Title, created.Body, created.Pinned);
        Notes = Sorted([.. Notes.Where(n => n.Id != created.NoteId), item]);
        return Task.FromResult<Result<Unit>>(Unit.Value);
    }

    public Task<Result<Unit>> HandleAsync(IEnvelope<NoteDeleted> envelope) {
        Notes = [.. Notes.Where(n => n.Id != envelope.Message.NoteId)];
        return Task.FromResult<Result<Unit>>(Unit.Value);
    }

    protected override Task OnShownAsync() => LoadAsync();

    static string RowAction(string action, Guid id) => $"{action}:{id}";

    static IReadOnlyList<NoteItem> Sorted(IEnumerable<NoteItem> notes) =>
        [.. notes.OrderByDescending(n => n.Pinned).ThenBy(n => n.Title, StringComparer.Ordinal)];

    Task LoadAsync() => Run(new ListNotesRequest(), listed => {
        Notes = Sorted(listed.Notes.Select(n => Item(n.Id, n.Title, n.Body, n.Pinned)));
        loaded = true;
    });

    Task DeleteAsync(Guid id) => Run(new DeleteNoteRequest(id), RowAction(nameof(DeleteAsync), id));

    Task CopyAsync(Guid id) => Run(new CopyNoteRequest(id), RowAction(nameof(CopyAsync), id));

    NoteItem Item(Guid id, string title, string body, bool pinned) =>
        new(id, title, body, pinned,
            Action(nameof(DeleteAsync), id, DeleteAsync),
            Action(nameof(CopyAsync), id, CopyAsync));

    ItemAction Action(string action, Guid id, Func<Guid, Task> runAsync) =>
        new(OpOf(RowAction(action, id)), () => runAsync(id));
}
