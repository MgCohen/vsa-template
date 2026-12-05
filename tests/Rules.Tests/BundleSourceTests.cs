using System.Text.Json;
using Tests.Shared;

namespace Rules.Tests;

[Category("Build")]
[Parallelizable(ParallelScope.Self)]
public sealed class BundleSourceTests {
    const string BundleFactsProject = "src/packages/BundleFacts/BundleFacts.csproj";

    static readonly string[] RuntimeProjects = [
        "src/framework/Kernel/Markers/Umpire.Markers.csproj",
        "src/framework/Components/Config/Umpire.Config.csproj",
        "src/framework/Components/Messages/Contracts/Umpire.Messages.Contracts.csproj",
        "src/framework/Kernel/Umpire.Kernels.csproj",
    ];

    static readonly string[] VsaProjects = [
        "src/packs/Vsa/Kernel/Composition/Umpire.Vsa.Composition.csproj",
        "src/packs/Vsa/Kernel/Domain/Umpire.Vsa.Domain.csproj",
        "src/packs/Vsa/Kernel/Infrastructure/Umpire.Vsa.Infrastructure.csproj",
        "src/packs/Vsa/Kernel/Presenters/Umpire.Vsa.Presenters.csproj",
        "src/packs/Vsa/Kernel/Contracts/Requests/Umpire.Vsa.Contracts.Requests.csproj",
        "src/packs/Vsa/Kernel/Contracts/Events/Umpire.Vsa.Contracts.Events.csproj",
        "src/packs/Vsa/Kernel/Contracts/Commands/Umpire.Vsa.Contracts.Commands.csproj",
        "src/packs/Vsa/Kernel/Handlers/Requests/Umpire.Vsa.Handlers.Requests.csproj",
        "src/packs/Vsa/Kernel/Handlers/Events/Umpire.Vsa.Handlers.Events.csproj",
        "src/packs/Vsa/Kernel/Handlers/Commands/Umpire.Vsa.Handlers.Commands.csproj",
        "src/packs/Vsa/Plugins/JsInterop/Contracts/Commands/Umpire.Vsa.Plugins.JsInterop.Contracts.csproj",
    ];

    static readonly string[] DefinitionProjects = [
        "src/architecture/Umpire.Architecture.csproj",
        "src/framework/Kernel/Definition/Umpire.Kernels.Definition.csproj",
    ];

    static readonly string[] WebProjects = [
        "src/framework/Hosts/Web/Umpire.Hosts.Web.csproj",
        "src/packs/Vsa/Kernel/Views/Umpire.Vsa.Views.csproj",
        "src/packs/Vsa/Plugins/JsInterop/Umpire.Vsa.Plugins.JsInterop.csproj",
    ];

    static IEnumerable<TestCaseData> Bundles() {
        yield return new TestCaseData("src/packages/Umpire/Umpire.csproj", RuntimeProjects).SetArgDisplayNames("Umpire");
        yield return new TestCaseData("src/packages/Vsa/Umpire.Vsa.Kernel.csproj", VsaProjects).SetArgDisplayNames("Umpire.Vsa");
        yield return new TestCaseData("src/packages/Definition/Umpire.Definition.csproj", DefinitionProjects)
            .SetArgDisplayNames("Umpire.Definition");
        yield return new TestCaseData("src/packages/VsaDefinition/Umpire.Vsa.Definition.csproj",
            new[] { "src/packs/Vsa/Definition/Umpire.Vsa.csproj" }).SetArgDisplayNames("Umpire.Vsa.Definition");
        yield return new TestCaseData("src/packages/Web/Umpire.Web.csproj", WebProjects).SetArgDisplayNames("Umpire.Web");
        yield return new TestCaseData("src/packages/Console/Umpire.Console.csproj",
            new[] { "src/framework/Hosts/Console/Umpire.Hosts.Console.csproj" }).SetArgDisplayNames("Umpire.Console");
        yield return new TestCaseData("src/packages/Binding/Umpire.Binding.csproj",
            new[] { "src/framework/Components/Binding/Umpire.Components.Binding.csproj" }).SetArgDisplayNames("Umpire.Binding");
        yield return new TestCaseData("src/packages/Testing/Umpire.Testing.csproj",
            new[] { "src/packs/Vsa/Tests/Unit/Umpire.Vsa.Testing.Unit.csproj" }).SetArgDisplayNames("Umpire.Testing");
    }

    [TestCaseSource(nameof(Bundles))]
    public void A_bundle_compiles_the_files_of_its_runtime_projects(string bundle, string[] projects) {
        var expected = projects.SelectMany(SourceFiles).ToHashSet(StringComparer.OrdinalIgnoreCase);

        Assert.That(SourceFiles(bundle).Order(StringComparer.OrdinalIgnoreCase),
            Is.EqualTo(expected.Order(StringComparer.OrdinalIgnoreCase)));
    }

    [TestCaseSource(nameof(Bundles))]
    public void A_bundle_lists_whole_folders_and_excludes_no_subfolder(string bundle, string[] projects) {
        var project = System.Xml.Linq.XDocument.Load(Repo.Path(bundle));
        var excludes = project.Descendants("Compile")
            .Select(item => (string?)item.Attribute("Exclude"))
            .Where(exclude => exclude is not null && exclude != "$(_UmpireNotBundled)");

        Assert.That(excludes, Is.Empty);
    }

    [Test]
    public void A_source_file_is_in_one_bundle_only() {
        var inMoreThanOne = Bundles()
            .SelectMany(bundle => SourceFiles((string)bundle.Arguments[0]!))
            .Where(file => !file.Contains("Polyfills~", StringComparison.Ordinal))
            .GroupBy(file => file, StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key);

        Assert.That(inMoreThanOne, Is.Empty);
    }

    [Test]
    public void The_bundle_facts_project_lists_the_runtime_projects_of_each_bundle() {
        var result = Dotnet.Run(Repo.Root, null, "msbuild", Repo.Path(BundleFactsProject), "-getItem:_UmpireBundleProject",
            "-nodeReuse:false").EnsureSuccess();
        var json = JsonDocument.Parse(result.Output[result.Output.IndexOf('{')..]);
        var listed = json.RootElement.GetProperty("Items").GetProperty("_UmpireBundleProject").EnumerateArray()
            .Select(item => $"{item.GetProperty("Bundle").GetString()}|{Relative(item.GetProperty("FullPath").GetString()!)}");
        var expected = Bundles().SelectMany(bundle => ((string[])bundle.Arguments[1]!)
            .Select(project => $"{bundle.ArgDisplayNames![0]}|{project}"));

        Assert.That(listed, Is.EquivalentTo(expected));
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

    static IEnumerable<string> SourceFiles(string project) {
        var result = Dotnet.Run(Repo.Root, null, "msbuild", Repo.Path(project), "-getItem:Compile", "-p:TargetFramework=net10.0",
            "-nodeReuse:false").EnsureSuccess();
        var json = JsonDocument.Parse(result.Output[result.Output.IndexOf('{')..]);
        return json.RootElement.GetProperty("Items").GetProperty("Compile").EnumerateArray()
            .Select(item => Path.GetFullPath(item.GetProperty("FullPath").GetString()!))
            .ToList();
    }
}
