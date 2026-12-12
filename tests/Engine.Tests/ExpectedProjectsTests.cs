using Blocks.Domain.Shared;
using Blocks.Infrastructure;
using Facts.Domain.Shared;
using StateHelpers;
using Tests.Shared;
using Umpire.CheckModel;

namespace Engine.Tests;

[Parallelizable(ParallelScope.Self)]
public sealed class ExpectedProjectsTests {
    static readonly IReadOnlyDictionary<string, ProjectSources> NoFacts = new Dictionary<string, ProjectSources>();

    [Test]
    public void Each_project_file_of_the_block_is_expected_with_the_assembly_name_of_its_facts_file() {
        var block = TempFolder.Create();
        try {
            var file = Project(block, "One", "One.csproj");
            Project(block, "Two", "Two.csproj");
            var facts = new Dictionary<string, ProjectSources>(StringComparer.OrdinalIgnoreCase) {
                ["Game.One"] = new([], []) { ProjectFile = file },
            };

            var names = ExpectedProjects.Of(block, [], [], facts);

            Assert.That(names, Is.EqualTo(new[] { "Game.One", "Two" }));
        } finally {
            TempFolder.Delete(block);
        }
    }

    [Test]
    public void The_definition_project_an_inner_block_and_an_ignored_folder_are_not_expected() {
        var block = TempFolder.Create();
        try {
            Project(block, "App", "App.csproj");
            Project(block, "Definition", "App.Definition.csproj");
            Project(block, "Inner", "Inner.csproj");
            Project(block, "Cache", "Cache.csproj");

            var names = ExpectedProjects.Of(block, [Path.Combine(block, "Inner")], ["Cache"], NoFacts);

            Assert.That(names, Is.EqualTo(new[] { "App" }));
        } finally {
            TempFolder.Delete(block);
        }
    }

    [Test]
    public void The_assembly_definition_files_of_a_unity_block_name_the_projects() {
        var block = TempFolder.Create();
        try {
            Project(block, ".", "Assembly-CSharp.csproj");
            Directory.CreateDirectory(Path.Combine(block, "Core"));
            File.WriteAllText(Path.Combine(block, "Core", "Core.asmdef"), """{ "name": "Game.Core" }""");
            Directory.CreateDirectory(Path.Combine(block, "Library", "PackageCache", "UI"));
            var package = Path.Combine(block, "Library", "PackageCache", "UI", "UI.asmdef");
            File.WriteAllText(package, """{ "name": "UnityEngine.UI" }""");

            var names = ExpectedProjects.Of(block, [], [], NoFacts);

            Assert.That(names, Is.EqualTo(new[] { "Game.Core" }));
        } finally {
            TempFolder.Delete(block);
        }
    }

    [Test]
    public void A_used_block_is_checked_with_each_of_its_projects_and_the_block_of_the_job_with_the_projects_of_its_bin() {
        var tree = new BlockTree(new BlockEntry("C:/used", EntryForm.App, null, "C:/used"), []);
        var found = new FindBlocksResult([], tree, new BinIndex("", [], [])) {
            Projects = ["Used.One", "Used.Two"],
            NoFacts = ["Used.Two"],
        };

        string[] both = ["Used.One", "Used.Two"];
        Assert.That(found.ProjectsToCheck(isUsed: true, ["Used.One"]), Is.EqualTo(both));
        Assert.That(found.ProjectsToCheck(isUsed: false, ["Used.One"]), Is.EqualTo(both));
        Assert.That(found.ProjectsToCheck(isUsed: false, []), Is.EqualTo(new[] { "Used.Two" }));
    }

    [Test]
    public void The_check_of_a_used_block_reads_the_facts_of_a_project_that_the_host_does_not_reference() {
        using var state = new StateBlock();
        state.Save(CheckModel.Tests.Samples.Rows("Used.One", []));
        state.Save(CheckModel.Tests.Samples.Rows("Used.Two", []));

        var own = StateModel.OwnOf(state.Files, state.Block, ["Used.One", "Used.Two"]);

        Assert.That(own.Select(s => s.ProjectFacts.Project), Is.EquivalentTo(new[] { "Used.One", "Used.Two" }));
    }

    static string Project(string block, string folder, string name) {
        var path = Path.GetFullPath(Path.Combine(block, folder));
        Directory.CreateDirectory(path);
        var file = Path.Combine(path, name);
        File.WriteAllText(file, "<Project Sdk=\"Microsoft.NET.Sdk\" />");
        return file;
    }
}
