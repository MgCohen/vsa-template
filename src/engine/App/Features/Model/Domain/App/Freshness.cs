namespace Umpire.CheckModel;

static class Freshness {
    public static IEnumerable<string> OldFiles(LoadedSnapshot snapshot, IFileState files) => snapshot.Snapshot.Written <= 0
        ? []
        : snapshot.Snapshot.Files.Select(snapshot.FileOf).Where(file => files.IsNewer(file, snapshot.Snapshot.Written));

    public static bool IsCurrent(FileMark? mark, string block, IFileState files) => mark is null || files.IsCurrent(mark, block);
}
