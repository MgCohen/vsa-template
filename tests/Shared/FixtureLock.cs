using System.Collections.Immutable;

namespace Tests.Shared;

public static class FixtureLock {
    static readonly AsyncLocal<ImmutableHashSet<string>?> held = new();

    public static IDisposable Take(string fixture) {
        var before = held.Value ?? ImmutableHashSet.Create<string>(StringComparer.OrdinalIgnoreCase);
        if (before.Contains(fixture)) {
            return new Held(null, before);
        }
        var stream = FeedLock.Wait(Repo.Path("artifacts", "fixture-locks", fixture));
        held.Value = before.Add(fixture);
        return new Held(stream, before);
    }

    public static string? FixtureOf(string? path) {
        if (path is null) {
            return null;
        }
        var fixtures = Repo.Path("tests", "Fixtures") + Path.DirectorySeparatorChar;
        var full = Path.GetFullPath(path);
        if (!full.StartsWith(fixtures, StringComparison.OrdinalIgnoreCase)) {
            return null;
        }
        return full[fixtures.Length..].Split('/', '\\')[0] is { Length: > 0 } name ? name : null;
    }

    sealed class Held(FileStream? stream, ImmutableHashSet<string> before) : IDisposable {
        public void Dispose() {
            if (stream is not null) {
                held.Value = before;
                stream.Dispose();
            }
        }
    }
}
