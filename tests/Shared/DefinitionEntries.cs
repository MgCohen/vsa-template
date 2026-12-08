namespace Tests.Shared;

using System.IO.Enumeration;
using System.Text.Json;

public static class DefinitionEntries {
    public const string Target = "UmpireDefinitionEntries";

    public static string[] Arguments(string project) => ["msbuild", project, $"-t:{Target}", $"-getTargetResult:{Target}"];

    public static IReadOnlyList<string> Dlls(DotnetResult result, string pattern) {
        var items = JsonDocument.Parse(result.Output[result.Output.IndexOf('{')..]).RootElement
            .GetProperty("TargetResults").GetProperty(Target).GetProperty("Items");
        return [.. items.EnumerateArray().Select(item => item.GetProperty("Identity").GetString()!)
            .SelectMany(entry => Directory.Exists(entry)
                ? Directory.GetFiles(entry, pattern)
                : FileSystemName.MatchesSimpleExpression(pattern, Path.GetFileName(entry)) && File.Exists(entry) ? [entry] : [])];
    }
}
