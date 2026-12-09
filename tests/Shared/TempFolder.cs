namespace Tests.Shared;

using Umpire.IO;

public static class TempFolder {
    const int DeleteTries = 10;

    static readonly TimeSpan deleteWait = TimeSpan.FromMilliseconds(100);
    static readonly string[] buildOutputs = ["bin", "obj", "artifacts"];

    internal static string Base => Path.Combine(Path.GetTempPath(), "umpire");

    public static string Create() {
        var path = Path.Combine(Base, Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(path);
        return path;
    }

    public static string Stable(string name) {
        var id = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(Repo.Root + "|" + name)))[..8].ToLowerInvariant();
        var path = Path.Combine(Base, $"s{id}");
        if (TryDelete(path, DeleteTries) is { } error) {
            throw new IOException($"The test could not empty its folder {path}.", error);
        }
        Directory.CreateDirectory(path);
        return path;
    }

    public static void Delete(string path) => Delete(path, DeleteTries);

    public static void Copy(string from, string to, Func<string, bool>? skipFolder = null, bool keepTimes = false) {
        Directory.CreateDirectory(to);
        foreach (var file in Directory.EnumerateFiles(from)) {
            var target = Path.Combine(to, Path.GetFileName(file));
            File.Copy(file, target);
            if (keepTimes) {
                File.SetLastWriteTimeUtc(target, File.GetLastWriteTimeUtc(file));
            }
        }
        foreach (var folder in Directory.EnumerateDirectories(from)) {
            if (!(skipFolder ?? IsBuildOutput)(folder)) {
                Copy(folder, Path.Combine(to, Path.GetFileName(folder)), skipFolder, keepTimes);
            }
        }
    }

    internal static void DeleteUnused(string keep, TimeSpan life) {
        var before = DateTime.UtcNow - life;
        foreach (var folder in Directory.EnumerateDirectories(Base).Where(folder => !PathText.Equal(folder, keep))) {
            if (!Path.GetFileName(folder).StartsWith(LocalFeed.FeedPrefix, StringComparison.Ordinal)) {
                if (Directory.GetLastWriteTimeUtc(folder) < before && NewestWriteIn(folder) < before) {
                    Delete(folder, tries: 1);
                }
                continue;
            }
            if (LastUse(folder) >= before) {
                continue;
            }
            if (DeleteUnusedFeed(folder, before)) {
                DeleteLock(folder);
            }
        }
    }

    static void Delete(string path, int tries) {
        if (TryDelete(path, tries) is { } error) {
            Console.Error.WriteLine($"The test could not delete {path}: {error.Message}");
        }
    }

    static bool DeleteUnusedFeed(string feed, DateTime before) {
        using var taken = FeedLock.TryTake(feed);
        if (taken is null || LastUse(feed) >= before) {
            return false;
        }
        Delete(feed, tries: 1);
        return !Directory.Exists(feed);
    }

    static void DeleteLock(string feed) {
        try {
            File.Delete(FeedLock.PathOf(feed));
        } catch (Exception e) when (e is IOException or UnauthorizedAccessException) {
        }
    }

    static DateTime LastUse(string feed) {
        var ready = LocalFeed.Ready(feed);
        return File.Exists(ready) ? File.GetLastWriteTimeUtc(ready) : Directory.GetLastWriteTimeUtc(feed);
    }

    static bool IsBuildOutput(string folder) => buildOutputs.Contains(Path.GetFileName(folder));

    static Exception? TryDelete(string path, int tries) {
        for (var attempt = 1; ; attempt++) {
            try {
                if (Directory.Exists(path)) {
                    ClearReadOnly(path);
                    Directory.Delete(path, recursive: true);
                }
                return null;
            } catch (Exception e) when (e is IOException or UnauthorizedAccessException) {
                if (attempt >= tries) {
                    return e;
                }
                Thread.Sleep(deleteWait);
            }
        }
    }

    static void ClearReadOnly(string folder) {
        var options = new EnumerationOptions {
            RecurseSubdirectories = true,
            IgnoreInaccessible = true,
            AttributesToSkip = FileAttributes.ReparsePoint,
        };
        foreach (var entry in new DirectoryInfo(folder).EnumerateFileSystemInfos("*", options)) {
            if (entry.Attributes.HasFlag(FileAttributes.ReadOnly)) {
                entry.Attributes &= ~FileAttributes.ReadOnly;
            }
        }
    }

    static DateTime NewestWriteIn(string folder) {
        try {
            var options = new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true };
            return new DirectoryInfo(folder).EnumerateFileSystemInfos("*", options)
                .Select(entry => entry.LastWriteTimeUtc)
                .DefaultIfEmpty(DateTime.MinValue)
                .Max();
        } catch (IOException) {
            return DateTime.MaxValue;
        }
    }
}
