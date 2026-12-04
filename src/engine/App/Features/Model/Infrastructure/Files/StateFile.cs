namespace Umpire.CheckModel;

static class StateFile {
    const string LockExtension = ".lock";
    const int Tries = 100;
    const int WaitMilliseconds = 20;

    public static string Read(string file) => Retry(() => File.ReadAllText(file));

    public static bool Save(string file, string text, bool touch = false) {
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        using (Lock(file + LockExtension)) {
            if (Has(file, text)) {
                if (touch) {
                    Retry(() => Touch(file));
                }
                return false;
            }
            Write(file, text);
        }
        return true;
    }

    static void Write(string file, string text) {
        var temporary = $"{file}.{Guid.NewGuid():N}.tmp";
        try {
            File.WriteAllText(temporary, text);
            Retry(() => Move(temporary, file));
        } finally {
            File.Delete(temporary);
        }
    }

    static bool Has(string file, string text) => File.Exists(file) && Read(file) == text;

    static bool Touch(string file) {
        File.SetLastWriteTimeUtc(file, DateTime.UtcNow);
        return true;
    }

    static FileStream Lock(string file) => Retry(() =>
        new FileStream(file, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None, 1, FileOptions.DeleteOnClose));

    static bool Move(string from, string to) {
        if (File.Exists(to)) {
            File.Replace(from, to, null);
        } else {
            File.Move(from, to);
        }
        return true;
    }

    static T Retry<T>(Func<T> action) {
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
