namespace SessionNotes.Features.Notebook.Infrastructure;

public sealed class NoteStore {
    readonly object gate = new();
    readonly List<(Guid Id, string Title)> notes = [];

    public void Add(Guid id, string title) {
        lock (gate) {
            notes.Add((id, title));
        }
    }

    public IReadOnlyList<(Guid Id, string Title)> All() {
        lock (gate) {
            return [.. notes];
        }
    }
}
