namespace Umpire.CheckModel;

public sealed record CompiledFile(string Path, bool IsGenerated, IReadOnlyList<TypeFacts> Types);
