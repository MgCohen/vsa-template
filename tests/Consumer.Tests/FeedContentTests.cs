using System.IO.Compression;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text.Json.Nodes;
using Tests.Shared;

namespace Consumer.Tests;

[Category("Package")]
public sealed class FeedContentTests {
    [Test]
    public void Each_package_in_the_feed_has_the_product_name() {
        Assert.That(LocalFeed.Packages, Has.All.Matches<string>(id => id == "Umpire" || id.StartsWith("Umpire.", StringComparison.Ordinal)));
    }

    [Test]
    public void The_feed_has_the_tool_and_the_engine_package_and_no_sdk_package() {
        Assert.That(LocalFeed.Packages, Is.SupersetOf(new[] { "Umpire.Cli", "Umpire", "Umpire.Engine" }));
        Assert.That(LocalFeed.Packages, Has.No.Member("Umpire.Sdk").And.No.Member("Umpire.Sdk.Web").And.No.Member("Umpire.Engine.Build")
            .And.No.Member("Umpire.Kernels.Analyzers").And.No.Member("Umpire.Vsa.Analyzers"));
    }

    [Test]
    public void The_engine_package_holds_the_analyzer_entry_and_each_DLL_that_it_loads() =>
        Assert.That(Entries("Umpire.Engine"), Is.SupersetOf(new[] {
            "analyzers/dotnet/cs/Umpire.Engine.Analyzer.dll",
            "analyzers/dotnet/cs/Umpire.Engine.dll",
            "analyzers/dotnet/cs/Umpire.dll",
            "analyzers/dotnet/cs/Umpire.Vsa.dll",
            "analyzers/dotnet/cs/Microsoft.Extensions.DependencyInjection.dll",
            "analyzers/dotnet/cs/Microsoft.Bcl.AsyncInterfaces.dll",
        }));

    [TestCase("Umpire", "netstandard2.0")]
    [TestCase("Umpire.Vsa", "netstandard2.0")]
    [TestCase("Umpire.Definition", "netstandard2.0")]
    [TestCase("Umpire.Vsa.Definition", "netstandard2.0")]
    [TestCase("Umpire.Web", "net9.0")]
    [TestCase("Umpire.Console", "net8.0")]
    [TestCase("Umpire.Binding", "netstandard2.0")]
    [TestCase("Umpire.Testing", "net8.0")]
    public void A_bundle_package_holds_the_facts_of_its_DLL_next_to_the_DLL(string package, string target) =>
        Assert.That(Entries(package),
            Is.SupersetOf(new[] { $"lib/{target}/{package}.dll", $"lib/{target}/{package}.facts.json" }));

    [Test]
    public void The_engine_package_holds_no_library_facts() =>
        Assert.That(Entries("Umpire.Engine"), Has.None.Contains("/libraries/"));

    [Test]
    public void The_engine_package_holds_no_DLL_that_the_compiler_gives() =>
        Assert.That(Entries("Umpire.Engine").Where(entry => entry.StartsWith("analyzers/", StringComparison.Ordinal))
            .Select(entry => entry["analyzers/dotnet/cs/".Length..])
            .Where(name => name.StartsWith("Microsoft.CodeAnalysis", StringComparison.Ordinal)
                || (name.StartsWith("System.", StringComparison.Ordinal) && name != "System.Reflection.MetadataLoadContext.dll")),
            Is.Empty);

    [Test]
    public void The_core_package_brings_the_analyzer_of_the_engine() {
        var dependencies = Nuspec("Umpire").Descendants().Where(e => e.Name.LocalName == "dependency")
            .Where(e => (string?)e.Attribute("id") == "Umpire.Engine").ToList();
        Assert.That(dependencies, Is.Not.Empty);
        Assert.That(dependencies.Select(e => (string?)e.Attribute("exclude") ?? ""),
            Has.None.Contains("Analyzers").And.None.Contains("Build"));
    }

    [Test]
    public void The_core_package_depends_on_no_pack_and_no_definition_package() =>
        Assert.That(Dependencies("Umpire"), Has.None.StartsWith("Umpire.Vsa").And.None.Contains("Definition"));

    [Test]
    public void The_VSA_package_depends_on_the_core_and_on_no_definition_package() =>
        Assert.That(Dependencies("Umpire.Vsa"), Has.Member("Umpire").And.None.Contains("Definition"));

    [TestCase("Umpire.Web")]
    [TestCase("Umpire.Testing")]
    [TestCase("Umpire.Vsa.Definition")]
    public void A_package_with_VSA_code_depends_on_the_VSA_package(string package) =>
        Assert.That(Dependencies(package), Has.Member("Umpire.Vsa"));

    [Test]
    public void The_test_package_depends_on_the_definition_packages() =>
        Assert.That(Dependencies("Umpire.Testing"), Is.SupersetOf(new[] { "Umpire.Vsa", "Umpire.Definition", "Umpire.Vsa.Definition" }));

    [TestCase("Umpire", "Umpire.Architecture")]
    [TestCase("Umpire", "Umpire.Kernels.Blocks")]
    [TestCase("Umpire", "Umpire.Vsa")]
    [TestCase("Umpire.Vsa", "Umpire.Architecture")]
    [TestCase("Umpire.Vsa", "Umpire.Kernels")]
    [TestCase("Umpire.Vsa", "Umpire.Messages")]
    [TestCase("Umpire.Vsa", "Umpire.Vsa.Definition")]
    [TestCase("Umpire.Vsa", "Umpire.Vsa.Views")]
    public void A_runtime_DLL_holds_no_namespace_of_another_package(string package, string space) =>
        Assert.That(Namespaces(package), Has.None.EqualTo(space).And.None.StartsWith(space + "."));

    [TestCase("Umpire.Web", "lib/net9.0/Umpire.Web.dll")]
    [TestCase("Umpire.Console", "lib/net8.0/Umpire.Console.dll")]
    [TestCase("Umpire.Binding", "lib/netstandard2.0/Umpire.Binding.dll")]
    [TestCase("Umpire.Testing", "lib/net8.0/Umpire.Testing.dll")]
    [TestCase("Umpire.Cli", "tools/net8.0/any/Umpire.Cli.dll")]
    public void A_dotnet_package_has_only_the_library_of_its_lowest_framework(string package, string library) {
        var libraries = Entries(package)
            .Where(name => name.EndsWith($"/{Path.GetFileName(library)}", StringComparison.Ordinal))
            .ToList();

        Assert.That(libraries, Is.EqualTo(new[] { library }),
            "Each package targets the lowest framework that its code needs. See \"Runtime targets\" in docs/requirements.md.");
    }

    [Test]
    public void The_tool_runs_on_each_newer_runtime() {
        var options = JsonNode.Parse(Text("Umpire.Cli", "tools/net8.0/any/Umpire.Cli.runtimeconfig.json"))!["runtimeOptions"]!;

        Assert.That(options["rollForward"]?.GetValue<string>(), Is.EqualTo("Major"));
    }

    [Test]
    public void The_engine_package_has_the_rule_engine() =>
        Assert.That(Entries("Umpire.Engine"), Does.Contain("tools/net8.0/umpire-engine.dll"));

    [Test]
    public void The_engine_of_the_engine_package_targets_net8_with_roll_forward_Major() {
        var config = Text("Umpire.Engine", "tools/net8.0/umpire-engine.runtimeconfig.json");
        Assert.That(config, Does.Contain("\"tfm\": \"net8.0\"").And.Contain("\"rollForward\": \"Major\"")
            .And.Not.Contain("Microsoft.AspNetCore.App"), config);
    }

    static IReadOnlyList<string> Entries(string package) {
        using var nupkg = ZipFile.OpenRead(Path.Combine(LocalFeed.Path, $"{package}.{LocalFeed.Version}.nupkg"));
        return [.. nupkg.Entries.Select(e => e.FullName)];
    }

    static string Text(string package, string entry) {
        using var nupkg = ZipFile.OpenRead(Path.Combine(LocalFeed.Path, $"{package}.{LocalFeed.Version}.nupkg"));
        using var reader = new StreamReader(nupkg.GetEntry(entry)!.Open());
        return reader.ReadToEnd();
    }

    static IReadOnlyList<string> Dependencies(string package) =>
        [.. Nuspec(package).Descendants().Where(e => e.Name.LocalName == "dependency")
            .Select(e => (string?)e.Attribute("id") ?? "").Distinct()];

    static IReadOnlyList<string> Namespaces(string package) {
        using var nupkg = ZipFile.OpenRead(Path.Combine(LocalFeed.Path, $"{package}.{LocalFeed.Version}.nupkg"));
        using var stream = new MemoryStream();
        using (var dll = nupkg.GetEntry($"lib/netstandard2.0/{package}.dll")!.Open()) {
            dll.CopyTo(stream);
        }
        stream.Position = 0;
        using var pe = new PEReader(stream);
        var reader = pe.GetMetadataReader();
        return [.. reader.TypeDefinitions.Select(handle => reader.GetString(reader.GetTypeDefinition(handle).Namespace)).Distinct()];
    }

    static System.Xml.Linq.XDocument Nuspec(string package) {
        using var nupkg = ZipFile.OpenRead(Path.Combine(LocalFeed.Path, $"{package}.{LocalFeed.Version}.nupkg"));
        using var stream = nupkg.GetEntry($"{package}.nuspec")!.Open();
        return System.Xml.Linq.XDocument.Load(stream);
    }
}
