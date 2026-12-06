namespace ViewSpike.Features.Notebook.Presenters;

public sealed class NoteDraft {
    public string Title { get; set; } = "";
    public string Body { get; set; } = "";
    public bool Pinned { get; set; }
}
