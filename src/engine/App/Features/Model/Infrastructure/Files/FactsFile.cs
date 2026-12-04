namespace Umpire.CheckModel;

public static class FactsFile {
    public static bool Save(string file, Snapshot snapshot) => StateFile.Save(file, snapshot.Write(), touch: true);
}
