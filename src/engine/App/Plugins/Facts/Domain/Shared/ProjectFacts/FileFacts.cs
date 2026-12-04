namespace Umpire.CheckModel;

public sealed record FileFacts(string Path, bool IsGenerated, IReadOnlyList<TypeFacts> Types);
