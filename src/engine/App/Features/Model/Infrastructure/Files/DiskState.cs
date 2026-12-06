namespace Umpire.CheckModel;

using Facts.Infrastructure;

sealed class DiskState : IFileState {
    public static DiskState Instance { get; } = new();

    public bool IsCurrent(FileMark mark, string block) => DiskFiles.IsCurrent(mark, block);

    public bool IsNewer(string file, long ticks) => DiskFiles.IsNewer(file, ticks);

    public bool HasNewSources(Arch.SourceScope sources) => SourceFiles.HasNew(sources);

    public SourcePosition? Find(string file, string word, int fromLine, bool isDeclaration) =>
        SourceSearch.Find(file, word, fromLine, isDeclaration);
}
