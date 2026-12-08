namespace Changes.Infrastructure;

using Umpire.IO;

public static class FileContent {
    public static string Hash(string file) {
        try {
            if (!File.Exists(file)) {
                return "";
            }
            return FileHash.OfFile(file);
        } catch (Exception e) when (e is IOException or UnauthorizedAccessException) {
            return Guid.NewGuid().ToString();
        }
    }
}
