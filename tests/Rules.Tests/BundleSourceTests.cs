using System.Text.Json;
using Tests.Shared;

namespace Rules.Tests;

[Category("Build")]
[Parallelizable(ParallelScope.Self)]
public sealed class BundleSourceTests {
    const string BundleProject = "src/packages/Umpire/Umpire.csproj";

    [Test]
    public void A_source_file_is_in_one_bundle_only() {
        var inMoreThanOne = Items(BundleProject, "UmpireBundle")
            .SelectMany(bundle => SourceFiles(bundle.GetProperty("ProjectFile").GetString()!))
            .Where(file => !file.Contains("Polyfills~", StringComparison.Ordinal))
            .GroupBy(file => file, StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key);

        Assert.That(inMoreThanOne, Is.Empty);
    }

    static IEnumerable<JsonElement> Items(string project, string item, params string[] arguments) {
        var result = Dotnet.Run(Repo.Root, null, ["msbuild", Repo.Path(project), $"-getItem:{item}", .. arguments]).EnsureSuccess();
        return JsonDocument.Parse(result.Output[result.Output.IndexOf('{')..]).RootElement
            .GetProperty("Items").GetProperty(item).EnumerateArray().ToList();
    }

    static IEnumerable<string> SourceFiles(string bundle) =>
        Items(bundle, "Compile", "-t:_UmpireBundleSources").Select(item => Path.GetFullPath(item.GetProperty("FullPath").GetString()!));
}
