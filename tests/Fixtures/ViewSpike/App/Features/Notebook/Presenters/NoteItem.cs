namespace ViewSpike.Features.Notebook.Presenters;

using Umpire.Vsa.Presenters;

public sealed record NoteItem(Guid Id, string Title, string Body, bool Pinned, ItemAction Delete, ItemAction Copy) {
    public string PinnedText => Aria.Of(Pinned);
}
