namespace SessionNotes.Plugins.Sessions.Infrastructure;

public sealed class SessionTally {
    readonly List<string> seen = [];

    public int Count => seen.Count;

    public IReadOnlyList<string> Seen => seen;

    internal void Add(string eventName) => seen.Add(eventName);
}
