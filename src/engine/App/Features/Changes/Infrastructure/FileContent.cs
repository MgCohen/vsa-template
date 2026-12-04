namespace Changes.Infrastructure;

public static class FileContent {
    public static string Hash(string file) {
        try {
            if (!File.Exists(file)) {
                return "";
            }
            using var stream = File.OpenRead(file);
            return PlatformPolyfills.Sha256Hex(stream);
        } catch (Exception e) when (e is IOException or UnauthorizedAccessException) {
            return Guid.NewGuid().ToString();
        }
    }
}
