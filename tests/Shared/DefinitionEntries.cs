namespace Tests.Shared;

using System.IO.Enumeration;
using System.Text.Json;

public static class DefinitionEntries {
    public const string Target = "UmpireDefinitionEntries";

    public static string[] Arguments(string project) =>
        ["msbuild", project, $"-t:{Target}", $"-getTargetResult:{Target}"];

    public static IReadOnlyList<string> Of(DotnetResult result) =>
        [.. JsonDocument.Parse(result.Output[result.Output.IndexOf('{')..]).RootElement
            .GetProperty("TargetResults").GetProperty(Target).GetProperty("Items").EnumerateArray()
            .Select(item => item.GetProperty("Identity").GetString()!)];

    public static string Joined(DotnetResult result) =>
        string.Join(";", Of(result).Select(entry => entry.TrimEnd('/', Path.DirectorySeparatorChar)));

    public static IReadOnlyList<string> Dlls(DotnetResult result, string pattern) =>
        [.. Of(result).SelectMany(entry => Directory.Exists(entry)
            ? Directory.GetFiles(entry, pattern)
            : Matching(entry, pattern))];

    static string[] Matching(string file, string pattern) =>
        FileSystemName.MatchesSimpleExpression(pattern, Path.GetFileName(file)) && File.Exists(file) ? [file] : [];
}
