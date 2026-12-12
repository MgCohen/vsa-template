namespace OpenProbes;

public sealed class ProbeLog {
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
