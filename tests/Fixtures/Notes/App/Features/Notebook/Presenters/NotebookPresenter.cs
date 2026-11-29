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
    public OpState Load { get; } = new();
    public OpState Create { get; } = new();
    public OpState Delete { get; } = new();

    public Task LoadAsync() => Run(Load, Refresh);

    public Task CreateAsync(string title) => Run(Create, async () =>
        (await Bus.Publish(new CreateNoteRequest(SampleAuthor, title))).Error);

    public Task DeleteAsync(Guid id) => Run(Delete, async () =>
        (await Bus.Publish(new DeleteNoteRequest(id))).Error);

    public Task<Result<Unit>> HandleAsync(IEnvelope<NoteCreated> envelope) {
        var created = envelope.Message;
        Notes = [.. Notes.Where(n => n.Id != created.NoteId), new NoteItem(created.NoteId, created.Title)];
        return Task.FromResult<Result<Unit>>(Unit.Value);
    }

    public Task<Result<Unit>> HandleAsync(IEnvelope<NoteDeleted> envelope) {
        Notes = [.. Notes.Where(n => n.Id != envelope.Message.NoteId)];
        return Task.FromResult<Result<Unit>>(Unit.Value);
    }

    async Task<Error?> Refresh() {
        var listed = await Bus.Publish(new ListNotesRequest());
        if (listed.IsSuccess) {
            Notes = [.. listed.Value.Notes.Select(NoteItem.From)];
        }
        return listed.Error;
    }
}
