namespace ViewSpike.Features.Notebook.Domain;

using Umpire.Vsa.Domain;

public sealed class Note : Entity<NoteId> {
    public const int MaxTitleLength = 200;

    Note() { }

    public string Title { get; private set; } = "";
    public string Body { get; private set; } = "";
    public bool Pinned { get; private set; }

    public static bool IsValidTitle(string title) =>
        !string.IsNullOrWhiteSpace(title) && title.Trim().Length <= MaxTitleLength;

    public static Note Create(string title, string body, bool pinned) =>
        IsValidTitle(title)
            ? new Note { Id = new(Guid.NewGuid()), Title = title.Trim(), Body = body.Trim(), Pinned = pinned }
            : throw new ArgumentException($"A note title has 1 to {MaxTitleLength} characters.", nameof(title));
}
