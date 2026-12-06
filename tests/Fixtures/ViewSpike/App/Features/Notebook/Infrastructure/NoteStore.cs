namespace ViewSpike.Features.Notebook.Infrastructure;

using System.Collections.Concurrent;
using ViewSpike.Features.Notebook.Domain;

public sealed class NoteStore {
    internal ConcurrentDictionary<NoteId, Note> Notes { get; } = new();
}
