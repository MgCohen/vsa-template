namespace Build.Infrastructure;

public sealed record BuildLog(int ExitCode, IReadOnlyList<string> Lines);
