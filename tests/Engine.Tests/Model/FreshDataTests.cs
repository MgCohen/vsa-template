namespace CheckModel.Tests;

using Facts.Infrastructure;
using Microsoft.CodeAnalysis;
using Umpire.CheckModel;

public sealed class FreshDataTests {
    const string Screen = "namespace Sample;\npublic class Screen;\n";

    [Test]
    public void A_folder_with_a_new_file_lowers_an_empty_block_place() {
        using var build = new SampleBuild();
        var place = Samples.Part(Samples.Concept("Pack"), "Packs") with { IsGroup = true, IsBlockPlace = true };
        build.Save(Samples.Layers with { Parts = [.. Samples.Layers.Parts, place] });
        Directory.CreateDirectory(Path.Combine(build.Block, "Packs", "New"));
        build.Write("Ui/Screen.cs", Screen);
        build.Analyze(build.Compile("Sample", "Ui/Screen.cs"));
        Assert.That(Severities(build), Is.EqualTo(new[] { Severity.Error }));

        build.Write("Packs/New/NewPack.cs", "class NewPack;");

        Assert.That(Severities(build), Is.EqualTo(new[] { Severity.Warning }));
    }

    [Test]
    public void A_type_that_fits_two_parts_does_not_stop_the_job() {
        using var build = new SampleBuild();
        var parts = new[] { "First", "Second" }.Select(n =>
            Samples.Part(Samples.Concept(n), "") with { Folder = null, Types = [Samples.Name("Screen")] }).ToArray();
        build.Save(Samples.Layers with { Parts = [Samples.Part(Samples.Ui, "Ui", parts), Samples.Layers.Parts[1]], Uses = [] });
        build.Write("Ui/Screen.cs", Screen);
        build.Analyze(build.Compile("Sample", "Ui/Screen.cs"));

        var report = build.Check();

        Assert.That(report.Succeeded, Is.True);
    }

    [Test]
    public void A_new_file_in_a_marked_folder_makes_the_mark_old() {
        using var temp = new TempState();
        var folder = Directory.CreateDirectory(Path.Combine(temp.Block, "Definition")).FullName;
        File.WriteAllText(Path.Combine(folder, "A.cs"), "");
        var mark = DiskFiles.Mark(temp.Block, folder);
        Assert.That(DiskFiles.IsCurrent(mark, temp.Block), Is.True);

        File.WriteAllText(Path.Combine(folder, "B.cs"), "");

        Assert.That(DiskFiles.IsCurrent(mark, temp.Block), Is.False);
    }

    static IEnumerable<Severity> Severities(SampleBuild build) => build.Check().Findings
        .Where(f => RuleCodes.All.Contains(f.Code)).Select(f => f.Severity);
}
