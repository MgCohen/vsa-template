namespace Bus.Tests;

public sealed class Lines {
    readonly List<string> lines = [];

    public IReadOnlyList<string> All {
        get {
            lock (lines) {
                return [.. lines];
            }
        }
    }

    public void Add(string line) {
        lock (lines) {
            lines.Add(line);
        }
    }
}
