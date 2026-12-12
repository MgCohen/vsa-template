namespace Umpire.Vsa.Infrastructure;

using System.Text;

internal static class SafeFile {
    const string LockExtension = ".lock";
    const string TemporaryExtension = ".tmp";
    const int Tries = 100;
    const int WaitMilliseconds = 20;

    static readonly Encoding noBom = new UTF8Encoding(false);

    public static string? Read(string file) => File.Exists(file) ? Retry(() => File.ReadAllText(file)) : null;

    public static bool Write(string file, string text, bool touches) => Write(file, text, touches, noBom);

    public static bool Write(string file, string text, bool touches, Encoding encoding) {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(file))!);
        using (Lock(file + LockExtension)) {
            if (Read(file) == text) {
                if (touches) {
                    Retry(() => Touch(file));
                }
                return false;
            }
            if (IsLink(file)) {
                Retry(() => WriteInPlace(file, text, encoding));
                return true;
            }
            var temporary = $"{file}.{Guid.NewGuid():N}{TemporaryExtension}";
            try {
                File.WriteAllText(temporary, text, encoding);
                Retry(() => Move(temporary, file));
            } finally {
                File.Delete(temporary);
            }
            return true;
        }
    }

    public static void Delete(string file) => Retry(() => Remove(file));

    static bool Remove(string file) {
        File.Delete(file);
        return true;
    }

    static bool IsLink(string file) =>
        File.Exists(file) && File.GetAttributes(file).HasFlag(FileAttributes.ReparsePoint);

    static bool WriteInPlace(string file, string text, Encoding encoding) {
        File.WriteAllText(file, text, encoding);
        return true;
    }

    static bool Touch(string file) {
        File.SetLastWriteTimeUtc(file, DateTime.UtcNow);
        return true;
    }

    static FileStream Lock(string file) => Retry(() => new FileStream(
        file, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None, 1, FileOptions.DeleteOnClose));

    static bool Move(string from, string to) {
        if (File.Exists(to)) {
            File.Replace(from, to, null);
        } else {
            File.Move(from, to);
        }
        return true;
    }

    static TResult Retry<TResult>(Func<TResult> action) {
        for (var attempt = 1; ; attempt++) {
            try {
                return action();
            } catch (Exception e) when (attempt < Tries && CanPass(e)) {
                Thread.Sleep(WaitMilliseconds);
            }
        }
    }

    static bool CanPass(Exception e) =>
        e is UnauthorizedAccessException or IOException and not (FileNotFoundException or DirectoryNotFoundException);
}
