namespace Changes.Infrastructure;

public static class BlockStamp {
    public const string Extension = ".stamp";

    // The stamp file in the stamp folder: State/Stamps/, or artifacts~/umpire-checks of the block with no State/ folder
    // (RunOptions.BlockStamps).
    public static string FileIn(string stamps, string view) => Path.Combine(stamps, view + Extension);

    public static string? Read(string file) {
        try {
            return File.Exists(file) ? File.ReadAllText(file).Trim() : null;
        } catch (Exception e) when (e is IOException or UnauthorizedAccessException) {
            return null;
        }
    }

    public static string Write(string file, string hash) {
        var temporary = $"{file}.{Guid.NewGuid():N}.tmp";
        try {
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            File.WriteAllText(temporary, hash + Environment.NewLine);
            PlatformPolyfills.MoveOver(temporary, file);
        } catch (Exception e) when (e is IOException or UnauthorizedAccessException) {
            Remove(temporary);
        }
        return file;
    }

    static void Remove(string file) {
        try {
            File.Delete(file);
        } catch (Exception e) when (e is IOException or UnauthorizedAccessException) {
            return;
        }
    }
}
