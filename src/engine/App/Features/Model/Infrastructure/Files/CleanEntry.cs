namespace Umpire.CheckModel;

sealed record CleanEntry(string File, string Project, IReadOnlyList<string> Paths, long Written);
