namespace Facts.Domain.Shared.Compile;

public sealed record ModelSettings(string? ProjectFolder, string? Mode, IReadOnlyList<string> SourceFolders, bool Saves) {
    public string? Target { get; init; }

    public string? TargetFrameworks { get; init; }

    public string? ProjectFile { get; init; }

    public string? Library { get; init; }

    public string? LibraryRoot { get; init; }

    public IReadOnlyList<string> ReferenceFacts { get; init; } = [];

    public bool ChecksTypes { get; init; } = true;
}
