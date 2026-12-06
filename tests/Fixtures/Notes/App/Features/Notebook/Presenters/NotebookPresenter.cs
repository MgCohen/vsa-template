namespace Notes.Features.Notebook.Presenters;

using Notes.Features.Notebook.Slices.CreateNote;
using Notes.Features.Notebook.Slices.DeleteNote;
using Notes.Features.Notebook.Slices.ListNotes;
using Umpire.Messages.Contracts;
using Umpire.Vsa.Handlers.Events;
using Umpire.Vsa.Presenters;

public sealed class NotebookPresenter(IBus bus)
    : Presenter(bus), IIntegrationEventHandler<NoteCreated>, IIntegrationEventHandler<NoteDeleted> {
    static readonly Guid SampleAuthor = new("00000000-0000-0000-0000-000000000001");

    public IReadOnlyList<NoteItem> Notes { get; private set; } = [];

    public Op Load => OpOf(nameof(LoadAsync));

    public Op Create => OpOf(nameof(CreateAsync));

    public Op Delete => OpOf(nameof(DeleteAsync));

    public Task LoadAsync() => Run(new ListNotesRequest(), listed => Notes = [.. listed.Notes.Select(NoteItem.From)]);

    public Task CreateAsync(string title) => Run(new CreateNoteRequest(SampleAuthor, title));

    public Task DeleteAsync(Guid id) => Run(new DeleteNoteRequest(id));

    public Task<Result<Unit>> HandleAsync(IEnvelope<NoteCreated> envelope) {
        var created = envelope.Message;
        Notes = [.. Notes.Where(n => n.Id != created.NoteId), new NoteItem(created.NoteId, created.Title)];
        return Task.FromResult<Result<Unit>>(Unit.Value);
    }

    public Task<Result<Unit>> HandleAsync(IEnvelope<NoteDeleted> envelope) {
        Notes = [.. Notes.Where(n => n.Id != envelope.Message.NoteId)];
        return Task.FromResult<Result<Unit>>(Unit.Value);
    }

    protected override Task OnShownAsync() => LoadAsync();
}
