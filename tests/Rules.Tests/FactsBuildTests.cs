using Tests.Shared;

namespace Rules.Tests;

[Parallelizable(ParallelScope.Self)]
[Category("Package")]
public sealed class FactsBuildTests : ShopBuildTests {
    [Test]
    public void A_build_with_UmpireSaveFacts_false_writes_no_facts_file() {
        File.Delete(Facts("Shop"));

        var build = BuildWithNoRestore("-p:UmpireSaveFacts=false", "--no-incremental");

        Assert.That(build.Succeeded, Is.True, build.Output);
        Assert.That(File.Exists(Facts("Shop")), Is.False, build.Output);

        BuildWithNoRestore("--no-incremental").EnsureSuccess();

        Assert.That(File.Exists(Facts("Shop")), Is.True);
    }

    string Facts(string project) => Path.Combine(Workspace.Src, "State", "Facts", project + ".facts.json");
}
