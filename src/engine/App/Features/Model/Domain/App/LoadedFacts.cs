namespace Umpire.CheckModel;

public sealed record LoadedFacts(string Root, ProjectFacts ProjectFacts) {
    public static LoadedFacts Of(string block, ProjectFacts facts) => new(facts.Root is { Length: > 0 } root ? root : block, facts);

    public string FileOf(FileFacts file) => BlockPath.In(Root, file.Path);
}
