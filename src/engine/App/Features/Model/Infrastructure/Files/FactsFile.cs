namespace Umpire.CheckModel;

public static class FactsFile {
    public static bool Save(string file, ProjectFacts facts) => StateFile.Save(file, facts.Write(), touch: true);
}
