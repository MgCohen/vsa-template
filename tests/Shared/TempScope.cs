namespace Tests.Shared;

public sealed class TempScope : IDisposable {
    TempScope(string path) {
        Path = path;
    }

    public string Path { get; }

    public static TempScope Create() => new(TempFolder.Create());

    public void Dispose() => TempFolder.Delete(Path);
}
