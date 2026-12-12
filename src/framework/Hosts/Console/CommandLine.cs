namespace Umpire.Hosts.Console;

using System.Text.Json.Nodes;
using Umpire.Kernels;
using Umpire.Utility;

static class CommandLine {
    internal static string[] Options(string[] args) => [.. args.SkipWhile(IsWord)];

    internal static string? KeyOf(string[] args) {
        var words = args.TakeWhile(IsWord).Take(2).ToList();
        return words.Count == 0 ? null : string.Join("/", words);
    }

    internal static JsonObject ValuesOf(HostArguments arguments) {
        var values = new JsonObject();
        foreach (var pair in arguments.All) {
            values[KebabCase.ToPascal(pair.Key)] = pair.Value;
        }
        return values;
    }

    static bool IsWord(string arg) => !arg.StartsWith("-", StringComparison.Ordinal);
}
