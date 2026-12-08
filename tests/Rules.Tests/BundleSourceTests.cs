using System.Text.Json;
using Tests.Shared;

namespace Rules.Tests;

[Category("Build")]
[Parallelizable(ParallelScope.Self)]
public sealed class BundleSourceTests {
    const string BundleFactsProject = "src/packages/BundleFacts/BundleFacts.csproj";

    [Test]
    public void The_bundle_facts_project_lists_the_parts_of_the_bundle_map() {
        var result = Dotnet.Run(Repo.Root, null, "msbuild", Repo.Path(BundleFactsProject), "-getItem:_UmpireBundleProject",
            "-getItem:UmpireBundle").EnsureSuccess();
        var items = JsonDocument.Parse(result.Output[result.Output.IndexOf('{')..]).RootElement.GetProperty("Items");
        var listed = items.GetProperty("_UmpireBundleProject").EnumerateArray()
            .Select(item => $"{item.GetProperty("Bundle").GetString()}|{Relative(item.GetProperty("FullPath").GetString()!)}");
        var expected = items.GetProperty("UmpireBundle").EnumerateArray()
            .SelectMany(bundle => bundle.GetProperty("Parts").GetString()!
                .Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                .Select(part => $"{bundle.GetProperty("Identity").GetString()}|{Relative(Path.GetFullPath(part))}"));

        Assert.That(listed, Is.EquivalentTo(expected));
    }

    [Test]
    public void A_source_file_is_in_one_bundle_only() {
        var inMoreThanOne = Items(BundleFactsProject, "UmpireBundle")
            .SelectMany(bundle => SourceFiles(bundle.GetProperty("ProjectFile").GetString()!))
            .Where(file => !file.Contains("Polyfills~", StringComparison.Ordinal))
            .GroupBy(file => file, StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key);

        Assert.That(inMoreThanOne, Is.Empty);
    }

    [Test]
    public void The_bundle_facts_files_are_the_merge_of_the_facts_of_the_runtime_projects() {
        var list = Directory.GetFiles(Repo.Path("artifacts", "obj", "BundleFacts"), "bundle-facts.list",
                SearchOption.AllDirectories)
            .OrderByDescending(File.GetLastWriteTimeUtc).First();
        var folder = TempFolder.Create();
        try {
            var written = Umpire.CheckModel.Export.BundleFactsFiles.Write(list, folder);

            foreach (var file in written) {
                var committed = Repo.Path("src", "packages", "BundleFacts", Path.GetFileName(file));
                Assert.That(File.ReadAllText(committed), Is.EqualTo(File.ReadAllText(file)), Path.GetFileName(file));
            }
        } finally {
            TempFolder.Delete(folder);
        }
    }

    static string Relative(string path) => Path.GetRelativePath(Repo.Root, path).Replace('\\', '/');

    static IEnumerable<JsonElement> Items(string project, string item, params string[] arguments) {
        var result = Dotnet.Run(Repo.Root, null, ["msbuild", Repo.Path(project), $"-getItem:{item}", .. arguments]).EnsureSuccess();
        return JsonDocument.Parse(result.Output[result.Output.IndexOf('{')..]).RootElement
            .GetProperty("Items").GetProperty(item).EnumerateArray().ToList();
    }

    static IEnumerable<string> SourceFiles(string bundle) =>
        Items(bundle, "Compile", "-t:_UmpireBundleSources").Select(item => Path.GetFullPath(item.GetProperty("FullPath").GetString()!));
}
