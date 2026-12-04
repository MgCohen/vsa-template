namespace Umpire.CheckModel;

sealed record CleanEntry(string File, string Project, string? ProjectFile, IReadOnlyList<string> Paths, long Written);
