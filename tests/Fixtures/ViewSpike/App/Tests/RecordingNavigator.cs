namespace ViewSpike.Tests;

using ViewKit.Presenters;

public sealed class RecordingNavigator : INavigator {
    public List<string> Paths { get; } = [];

    public void GoTo(string path) => Paths.Add(path);
}
