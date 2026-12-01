namespace Changes.Infrastructure;

// The run stamp file: State/Stamps/run-<hash>.stamp, or .umpire-check in the bin folder with no State/ folder (RunOptions).
public static class StampFile {
    public static string? Read(string file) => File.Exists(file) ? File.ReadAllText(file).Trim() : null;

    public static string Write(string file, string hash) {
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, hash + "\n");
        return file;
    }

    public static void Delete(string file) => File.Delete(file);
}