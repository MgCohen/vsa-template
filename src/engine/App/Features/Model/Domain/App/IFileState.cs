namespace Umpire.CheckModel;

public interface IFileState {
    bool IsCurrent(FileMark mark, string block);

    bool IsNewer(string file, long ticks);

    bool HasNewSources(Arch.SourceScope sources);

    SourcePosition? Find(string file, string word, int fromLine, bool isDeclaration);
}
