namespace Tests.Shared;

// Keeps the State/Stamps/ files under the given folders, and writes them back on Dispose.
// A test that runs the engine in process on a block of the repository writes stamps with the inputs of the test host
// (its entry assembly and its bin). No build writes these stamps back, so without this guard a test run changes the
// committed State/ files (#508). If the test host stops before Dispose, the changed stamps stay in the working tree.
public sealed class KeptStamps : IDisposable {
    const string StateFolder = "State";
    const string StampsFolder = "Stamps";
    static readonly string[] SkippedFolders = [".git", "artifacts", "bin", "obj", "node_modules", "Library", "Temp"];
    static readonly StringComparer Names = OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;

    readonly string[] roots;
    readonly Dictionary<string, Dictionary<string, byte[]>> kept;

    KeptStamps(string[] roots) {
        this.roots = roots;
        kept = Folders(roots).ToDictionary(folder => folder, Read, Names);
    }

    public static KeptStamps Under(params string[] roots) => new(roots);

    // The roots that hold each committed State/ folder of the repository.
    public static KeptStamps InRepo() => Under(Repo.Path("src"), Repo.Path("tests", "Fixtures"));

    // Restores the kept folders first, so a folder that cannot be deleted does not stop a restore.
    public void Dispose() {
        foreach (var (folder, files) in kept) {
            Restore(folder, files);
        }
        foreach (var folder in Folders(roots).Where(folder => !kept.ContainsKey(folder))) {
            Directory.Delete(folder, recursive: true);
        }
    }

    static void Restore(string folder, Dictionary<string, byte[]> files) {
        Directory.CreateDirectory(folder);
        foreach (var file in Directory.GetFiles(folder).Where(file => !files.ContainsKey(Path.GetFileName(file)))) {
            File.Delete(file);
        }
        foreach (var (name, bytes) in files) {
            var file = Path.Combine(folder, name);
            if (!File.Exists(file) || !File.ReadAllBytes(file).AsSpan().SequenceEqual(bytes)) {
                File.WriteAllBytes(file, bytes);
            }
        }
    }

    static Dictionary<string, byte[]> Read(string folder) =>
        Directory.GetFiles(folder).ToDictionary(file => Path.GetFileName(file), File.ReadAllBytes, Names);

    static IEnumerable<string> Folders(string[] roots) =>
        roots.Where(Directory.Exists).SelectMany(Search).Distinct(Names).ToList();

    static IEnumerable<string> Search(string folder) {
        foreach (var child in Directory.EnumerateDirectories(folder)) {
            var name = Path.GetFileName(child);
            if (SkippedFolders.Contains(name, StringComparer.OrdinalIgnoreCase)) {
                continue;
            }
            if (name == StampsFolder && Path.GetFileName(folder) == StateFolder) {
                yield return child;
                continue;
            }
            foreach (var found in Search(child)) {
                yield return found;
            }
        }
    }
}
