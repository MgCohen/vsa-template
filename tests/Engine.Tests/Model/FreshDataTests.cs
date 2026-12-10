namespace CheckModel.Tests;

using Operations.Domain.Shared;
using Facts.Infrastructure;
using Microsoft.CodeAnalysis;
using Umpire.CheckModel;

[Parallelizable(ParallelScope.Self)]
public sealed class FreshDataTests {
    const string Screen = "namespace Sample;\npublic class Screen;\n";
    const string Store = "namespace Sample;\npublic class Store {\n    public object Make() => new Screen();\n}\n";

    [Test]
    public void A_changed_file_of_the_same_project_lowers_a_trait_finding() {
        using var build = Built();
        Assert.That(Severities(build), Is.EqualTo(new[] { FindingSeverity.Error }));

        build.Write("Data/Other.cs", "namespace Sample;\npublic static class Other { }\n");

        Assert.That(Severities(build), Is.EqualTo(new[] { FindingSeverity.Warning }));
    }

    [Test]
    public void A_changed_file_of_a_referenced_project_does_not_lower_a_trait_finding() {
        using var build = Built();

        build.Write("Ui/Factory.cs", "namespace Sample;\npublic class Factory { }\n");

        Assert.That(Severities(build), Is.EqualTo(new[] { FindingSeverity.Error }));
    }

    [Test]
    public void A_type_that_fits_two_parts_is_a_finding_and_the_job_runs_to_its_end() {
        using var build = new SampleBuild();
        var parts = new[] { "First", "Second" }.Select(n =>
            Samples.Part(Samples.Concept(n), "") with { Folder = null, Types = [Samples.Name("Screen")] }).ToArray();
        build.Save(Samples.Layers with { Parts = [Samples.Part(Samples.Ui, "Ui", parts), Samples.Layers.Parts[1]], Uses = [] });
        build.Write("Ui/Screen.cs", Screen);
        build.Analyze(build.Compile("Sample", "Ui/Screen.cs"));

        var report = build.Check();

        Assert.That(report.Succeeded, Is.True);
        var finding = report.Findings.Single(f => f.Code == DataCodes.SharedFolder);
        Assert.That(finding.Message, Is.EqualTo(
            "Sample.Screen matches First and Second, which share one folder. Give each part a different type."));
        Assert.That(finding.Severity, Is.EqualTo(FindingSeverity.Warning));
        Assert.That(finding.Subject, Is.EqualTo(Samples.Ref("Screen")));
        Assert.That(finding.Kind, Is.EqualTo(FindingKind.Data));
        Assert.That(finding.Data?[DataCheck.PartsKey].Split(','), Has.Length.EqualTo(2));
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

    static SampleBuild Built() {
        var build = new SampleBuild();
        build.Save(Samples.Layers with {
            Traits = [Samples.Static(Samples.Data)],
        });
        build.Write("Ui/Screen.cs", Screen);
        build.Write("Ui/Factory.cs", "namespace Sample;\npublic class Factory;\n");
        build.Write("Data/Store.cs", Store);
        build.Write("Data/Other.cs", "namespace Sample;\npublic static class Other;\n");
        var ui = build.Compile("Ui", "Ui/Screen.cs", "Ui/Factory.cs");
        build.Analyze(ui);
        build.Analyze(build.Compile("Data", [ui], "Data/Store.cs", "Data/Other.cs"));
        return build;
    }

    static IEnumerable<FindingSeverity> Severities(SampleBuild build) => build.Check().Findings
        .Where(f => f.Code == RuleCodes.WrongTrait).Select(f => f.Severity);
}
