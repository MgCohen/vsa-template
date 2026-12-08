namespace Umpire.Cli.Features.Checks.Infrastructure;

using System.Text.Json;
using Umpire.Cli.Plugins.Commands.Domain.Shared;
using Umpire.Cli.Plugins.Commands.Infrastructure;

sealed record AppEngine(string File, string RollForward, string Bin, string Block, IReadOnlyList<string> Definitions) {
    const string EngineFile = "UmpireEngineFile";
    const string EngineRollForward = "UmpireEngineRollForward";
    const string TargetDir = "TargetDir";
    const string UmpireBlock = "UmpireBlock";
    const string DefaultRollForward = "LatestMajor";
    const string DefinitionEntries = "UmpireDefinitionEntries";

    static readonly string[] properties = [EngineFile, EngineRollForward, TargetDir, UmpireBlock];

    public static AppEngine Of(string block, string? configuration) {
        var project = Path.Combine(block, RootProject.Name(block) + ".csproj");
        string[] build = configuration is null ? [] : [$"-p:Configuration={configuration}"];
        DotnetRun read;
        try {
            read = Dotnet.RunWithoutNodeReuse(block, [
                "msbuild", project, "-restore", "-nologo",
                $"-t:{DefinitionEntries}", $"-getTargetResult:{DefinitionEntries}",
                .. properties.Select(name => $"-getProperty:{name}"), .. build]);
        } catch (TimeoutException e) {
            throw new UmpireException($"The restore of {project} did not end in time. {e.Message}");
        }
        if (read.ExitCode != 0) {
            throw new UmpireException($"The restore of {project} failed with exit code {read.ExitCode}. "
                + $"Fix the restore, then run 'umpire check' again.{Environment.NewLine}{read.Output.Trim()}");
        }
        return FromProperties(block, read.Output);
    }

    public IReadOnlyList<string> CheckArguments(string block, string? mode) {
        string[] blockArgument = Block.Length > 0 ? ["--block", Trimmed(Block)] : [];
        string[] modeArgument = mode is null ? [] : ["--mode", mode];
        string[] definitionsArgument = Definitions.Count > 0
            ? ["--definitions", string.Join(";", Definitions.Select(Trimmed))]
            : [];
        return ["exec", "--roll-forward", RollForward, File, "jobs", "check",
            "--project", Trimmed(block), "--bin", Trimmed(Bin), .. definitionsArgument, .. blockArgument,
            .. modeArgument];
    }

    internal static AppEngine FromProperties(string block, string output) {
        var start = output.IndexOf('{');
        if (start < 0) {
            throw new UmpireException($"MSBuild gave no properties for the app in {block}: {output.Trim()}");
        }
        var json = Parse(block, output[start..]);
        var values = json.GetProperty("Properties");
        var engine = new AppEngine(
            Value(values, EngineFile),
            Value(values, EngineRollForward) is { Length: > 0 } rollForward ? rollForward : DefaultRollForward,
            Value(values, TargetDir),
            Value(values, UmpireBlock),
            Entries(json));
        engine.EnsureFound();
        return engine;
    }

    static JsonElement Parse(string block, string json) {
        try {
            var root = JsonDocument.Parse(json).RootElement;
            _ = root.GetProperty("Properties");
            return root.Clone();
        } catch (Exception e) when (e is JsonException or KeyNotFoundException or InvalidOperationException) {
            throw new UmpireException($"MSBuild gave no properties for the app in {block}: {json.Trim()}");
        }
    }

    static IReadOnlyList<string> Entries(JsonElement json) =>
        json.TryGetProperty("TargetResults", out var results)
            && results.TryGetProperty(DefinitionEntries, out var result)
            && result.TryGetProperty("Items", out var items)
            ? [.. items.EnumerateArray().Select(item => item.GetProperty("Identity").GetString() ?? "")
                .Where(entry => entry.Length > 0)]
            : [];

    static string Value(JsonElement values, string name) =>
        values.TryGetProperty(name, out var value) ? value.GetString() ?? "" : "";

    static string Trimmed(string folder) => Path.GetFullPath(folder).TrimEnd('/', '\\');

    void EnsureFound() {
        if (File.Length == 0) {
            throw new UmpireException("The app has no rule engine, so 'umpire check' cannot run. "
                + "Add the package Umpire.Engine to the root project: "
                + "<PackageReference Include=\"Umpire.Engine\" Version=\"<version>\" PrivateAssets=\"all\" />.");
        }
        if (Bin.Length == 0) {
            throw new UmpireException("The root project has no single output folder, so 'umpire check' cannot run. "
                + "Give the root project one TargetFramework.");
        }
        if (!System.IO.File.Exists(File)) {
            throw new UmpireException($"The rule engine {File} does not exist. "
                + "Restore the app with 'dotnet restore', then run 'umpire check' again.");
        }
    }
}
