namespace MessageHooks;

public sealed class MessageLog {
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
