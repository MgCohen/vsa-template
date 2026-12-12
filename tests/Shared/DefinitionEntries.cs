namespace Tests.Shared;

using System.IO.Enumeration;
using System.Text.Json;

public static class DefinitionEntries {
    public const string Target = "UmpireDefinitionEntries";

    public static string[] Arguments(string project) =>
        ["msbuild", project, $"-t:{Target}", $"-getTargetResult:{Target}"];

    public static IReadOnlyList<string> Of(DotnetResult result) => Items(result.Output[result.Output.IndexOf('{')..]);

    public static IReadOnlyList<string> Read(string folder, string project) {
        var results = TempFolder.Create();
        try {
            var file = Path.Combine(results, "entries.json");
            Dotnet.Run(folder, null, [.. Arguments(project), $"-getResultOutputFile:{file}"]).EnsureSuccess();
            return Items(File.ReadAllText(file));
        } finally {
            TempFolder.Delete(results);
        }
    }

    public static string Joined(DotnetResult result) => Joined(Of(result));

    public static string Joined(IReadOnlyList<string> entries) =>
        string.Join(";", entries.Select(entry => entry.TrimEnd('/', Path.DirectorySeparatorChar)));

    public static IReadOnlyList<string> Dlls(DotnetResult result, string pattern) =>
        [.. Of(result).SelectMany(entry => Directory.Exists(entry)
            ? Directory.GetFiles(entry, pattern)
            : Matching(entry, pattern))];

    static IReadOnlyList<string> Items(string json) =>
        [.. JsonDocument.Parse(json).RootElement
            .GetProperty("TargetResults").GetProperty(Target).GetProperty("Items").EnumerateArray()
            .Select(item => item.GetProperty("Identity").GetString()!)];

    static string[] Matching(string file, string pattern) =>
        FileSystemName.MatchesSimpleExpression(pattern, Path.GetFileName(file)) && File.Exists(file) ? [file] : [];
}
