namespace Tests.Shared;

using System.Reflection;
using Umpire.IO;

public static class Repo {
    public static string Root { get; } =
        typeof(Repo).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().Single(a => a.Key == "RepoRoot").Value!;

    public static string Configuration { get; } = new DirectoryInfo(AppContext.BaseDirectory).Name;

    public static string Path(params string[] parts) => System.IO.Path.Combine([Root, .. parts]);

    public static string SlashOf(string relativeTo, string path) => PathText.SlashOf(relativeTo, path);
}
