using System.Collections.Concurrent;
using Tests.Shared;
using Umpire.IO;

namespace Engine.Tests;

static class EngineFixture {
    static readonly string fixtures = Repo.Path("tests", "Fixtures");
    static readonly string sources = Repo.Path("src");
    static readonly ConcurrentDictionary<string, int> held = new(StringComparer.Ordinal);

    public static IDisposable Take(string fixture) {
        var key = $"{TestContext.CurrentContext.Test.ID}|{fixture}";
        if (held.TryGetValue(key, out var count) && count > 0) {
            held[key] = count + 1;
            return new Held(key, null);
        }
        var taken = FixtureLock.Take(fixture);
        held[key] = 1;
        return new Held(key, taken);
    }

    public static IDisposable ForFolder(string folder) => NameOf(folder) is { } name ? Take(name) : new Held("", null);

    public static string? NameOf(string folder) {
        var inFixtures = PathText.Of(fixtures, folder);
        if (!PathText.IsOutside(inFixtures) && inFixtures != ".") {
            return inFixtures.Split('/', '\\')[0];
        }
        return PathText.IsUnder(sources, folder) ? "src" : null;
    }

    sealed class Held(string key, IDisposable? taken) : IDisposable {
        bool disposed;

        public void Dispose() {
            if (disposed || key.Length == 0) {
                return;
            }
            disposed = true;
            if (held.AddOrUpdate(key, 0, (_, count) => count - 1) == 0) {
                held.TryRemove(key, out _);
                taken?.Dispose();
            }
        }
    }
}
