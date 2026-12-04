namespace Umpire.CheckModel;

static class Freshness {
    public static IEnumerable<string> OldFiles(LoadedFacts facts, IFileState files) => facts.ProjectFacts.Written <= 0
        ? []
        : facts.ProjectFacts.Files.Select(facts.FileOf).Where(file => files.IsNewer(file, facts.ProjectFacts.Written));

    public static bool IsCurrent(FileMark? mark, string block, IFileState files) => mark is null || files.IsCurrent(mark, block);
}
