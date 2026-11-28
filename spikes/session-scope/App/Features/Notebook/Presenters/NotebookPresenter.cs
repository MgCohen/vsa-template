namespace SessionNotes.Features.Notebook.Presenters;

using SessionNotes.Features.Notebook.Slices.CreateNote;
using SessionNotes.Features.Notebook.Slices.ListNotes;
using SessionNotes.Plugins.Sessions.Handlers.Events;
using SessionNotes.Plugins.Sessions.Infrastructure;
using Umpire.Messages.Contracts;
using Umpire.Vsa.Contracts.Requests;
using Umpire.Vsa.Handlers.Events;

public sealed class NotebookPresenter(IRequestSender requests, Session session)
    : ISessionHandler, IIntegrationEventHandler<NoteCreated> {
    readonly List<NoteDto> notes = [];
    readonly List<string> trace = [];

    public event Action? Changed;

    public IReadOnlyList<NoteDto> Notes => notes;

    public IReadOnlyList<string> Trace => trace;

    public string? Error { get; private set; }

    public Session Session => session;

    public bool Subscribed { get; private set; }

    public async Task LoadAsync() {
        session.Subscribe<NoteCreated>();
        Subscribed = true;
        var listed = await requests.SendAsync(new ListNotesRequest());
        if (listed.IsSuccess) {
            foreach (var note in listed.Value.Notes) {
                Upsert(note);
            }
        }
        Changed?.Invoke();
    }

    public async Task CreateAsync(string title) {
        var created = await requests.SendAsync(new CreateNoteRequest(title));
        trace.Add(created.IsSuccess ? "response" : "error");
        Error = created.Error?.Message;
        Changed?.Invoke();
    }

    public Task<Result<Unit>> HandleAsync(IEnvelope<NoteCreated> envelope) {
        trace.Add("event");
        Upsert(new NoteDto(envelope.Message.NoteId, envelope.Message.Title));
        Changed?.Invoke();
        return Task.FromResult<Result<Unit>>(Unit.Value);
    }

    void Upsert(NoteDto note) {
        if (!notes.Exists(n => n.Id == note.Id)) {
            notes.Add(note);
        }
    }
}
