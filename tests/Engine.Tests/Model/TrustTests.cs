namespace CheckModel.Tests;

using Facts.Infrastructure;
using Microsoft.CodeAnalysis;
using Umpire.CheckModel;

public sealed class TrustTests {
    static Definition Traited => Samples.Layers with {
        Traits = [new TraitRule([Samples.Entry(Samples.Ui)], [0], new Trait(TraitKind.Static, []))],
    };

    [Ignore("No rule check gives UMP020303 until the new AreCheck of D7 lane B. See issue 565.")]
    [Test]
    public void A_use_of_an_old_type_is_a_warning_in_the_command() {
        using var build = Wrong();
        Assert.That(build.Check().HasErrors, Is.True);
        build.Write("Ui/Screen.cs", "namespace Sample;\n\npublic class Screen;\n");

        var report = build.Check();

        Assert.That(report.Findings.Where(f => f.Code == RuleCodes.WrongTrait).Select(f => f.Severity), Is.EqualTo(new[] { Severity.Warning }));
    }

    [Ignore("No rule check gives UMP020303 until the new AreCheck of D7 lane B. See issue 565.")]
    [Test]
    public void A_type_with_an_old_base_type_gives_a_warning() {
        using var build = new SampleBuild("Ui", "Data");
        build.Save(Samples.Layers with { Traits = [new TraitRule([Samples.Entry(Samples.Data)], [1], new Trait(TraitKind.Static, []))] });
        build.Write("Ui/Base.cs", "namespace Sample;\npublic class Base;\n");
        build.Write("Data/Store.cs", "namespace Sample;\npublic class Store : Base;\n");
        var ui = build.Compile("Ui", "Ui/Base.cs");
        build.Analyze(ui);
        Assert.That(build.Analyze(build.Compile("Data", [ui], "Data/Store.cs")).Single(d => d.Id == RuleCodes.WrongTrait).Severity, Is.EqualTo(DiagnosticSeverity.Error));
        build.Write("Ui/Base.cs", "namespace Sample;\npublic class Base { }\n");

        var diagnostics = build.Analyze(build.Compile("Data", [ui], "Data/Store.cs"));

        Assert.That(diagnostics.Where(d => d.Id == RuleCodes.WrongTrait).Select(d => d.Severity), Is.EqualTo(new[] { DiagnosticSeverity.Warning }));
    }

    [Ignore("No rule check gives UMP020303 until the new AreCheck of D7 lane B. See issue 565.")]
    [Test]
    public void A_helper_with_an_old_user_gives_a_warning() {
        using var build = new SampleBuild("First", "Second");
        var parent = Samples.Part(Samples.Data, "Data", Samples.Part(Samples.Ui, "Ui") with { Folder = null, Types = [Samples.Name("IUser")] });
        build.Save(Samples.Layers with {
            Parts = [parent], Uses = [], Traits = [new TraitRule([Samples.Entry(Samples.Data)], [0], new Trait(TraitKind.Static, []))],
        });
        build.Write("Data/Helper.cs", "namespace Sample;\npublic class Helper;\n");
        build.Write("Data/User.cs", "namespace Sample;\npublic interface IUser;\npublic class User : IUser;\n");
        build.Analyze(build.Compile("Second", "Data/User.cs"));
        var user = build.Write("Data/User.cs", "namespace Sample;\npublic interface IUser;\npublic class User : IUser { }\n");
        File.SetLastWriteTimeUtc(user, File.GetLastWriteTimeUtc(build.FactsFileOf("Second")).AddSeconds(2));

        var diagnostics = build.Analyze(build.Compile("First", "Data/Helper.cs"));

        Assert.That(diagnostics.Where(d => d.Id == RuleCodes.WrongTrait).Select(d => d.Severity), Is.EqualTo(new[] { DiagnosticSeverity.Warning }));
    }

    [Ignore("No rule check gives UMP020303 until the new AreCheck of D7 lane B. See issue 565.")]
    [Test]
    public void An_old_definition_file_gives_warnings() {
        using var build = Wrong();
        var source = build.Write("Definition/Layers.cs", "first");
        build.Save(Traited, sources: ["Definition/Layers.cs"]);
        var facts = File.GetLastWriteTimeUtc(build.FactsFileOf(SampleState.DefinitionProject));
        File.SetLastWriteTimeUtc(source, facts.AddSeconds(-2));
        Assert.That(build.Check().HasErrors, Is.True);

        build.Write("Definition/Layers.cs", "second");
        File.SetLastWriteTimeUtc(source, facts.AddSeconds(2));
        var report = build.Check();

        Assert.That(report.Findings.Where(f => f.Code == RuleCodes.WrongTrait).Select(f => f.Severity), Is.EqualTo(new[] { Severity.Warning }));
    }

    [Test]
    public void An_old_definition_file_gives_old_facts_and_an_incomplete_report() {
        using var build = Wrong();
        var source = build.Write("Definition/Layers.cs", "first");
        build.Save(Traited, sources: ["Definition/Layers.cs"]);
        var facts = File.GetLastWriteTimeUtc(build.FactsFileOf(SampleState.DefinitionProject));
        File.SetLastWriteTimeUtc(source, facts.AddSeconds(-2));

        build.Write("Definition/Layers.cs", "second");
        File.SetLastWriteTimeUtc(source, facts.AddSeconds(2));
        var report = build.Check();

        Assert.That(report.Findings.Select(f => f.Code), Has.Member(DataCodes.OldFacts).And.Member(DataCodes.NotComplete));
        Assert.That(report.IsComplete, Is.False);
    }

    [Ignore("No rule check gives UMP020303 until the new AreCheck of D7 lane B. See issue 565.")]
    [Test]
    public void A_definition_source_newer_than_the_definition_file_gives_warnings_and_a_rebuild_with_no_change_does_not() {
        using var build = Wrong();
        var source = build.Write("Definition/Layers.cs", "first");
        build.Save(Traited, sources: ["Definition/Layers.cs"]);
        var definition = File.GetLastWriteTimeUtc(build.DefinitionFile);
        File.SetLastWriteTimeUtc(source, definition.AddSeconds(-2));
        File.SetLastWriteTimeUtc(build.FactsFileOf(SampleState.DefinitionProject), definition.AddSeconds(2));

        var rebuilt = build.Check();
        File.SetLastWriteTimeUtc(source, definition.AddSeconds(1));
        var changed = build.Check();

        Assert.Multiple(() => {
            Assert.That(rebuilt.HasErrors, Is.True);
            Assert.That(changed.Findings.Where(f => f.Code == RuleCodes.WrongTrait).Select(f => f.Severity), Is.EqualTo(new[] { Severity.Warning }));
        });
    }

    [Test]
    public void A_definition_source_newer_than_the_definition_file_gives_old_facts_and_a_rebuild_with_no_change_does_not() {
        using var build = Wrong();
        var source = build.Write("Definition/Layers.cs", "first");
        build.Save(Traited, sources: ["Definition/Layers.cs"]);
        var definition = File.GetLastWriteTimeUtc(build.DefinitionFile);
        File.SetLastWriteTimeUtc(source, definition.AddSeconds(-2));
        File.SetLastWriteTimeUtc(build.FactsFileOf(SampleState.DefinitionProject), definition.AddSeconds(2));

        var rebuilt = build.Check();
        File.SetLastWriteTimeUtc(source, definition.AddSeconds(1));
        var changed = build.Check();

        Assert.Multiple(() => {
            Assert.That(rebuilt.Findings.Select(f => f.Code), Has.No.Member(DataCodes.OldFacts));
            Assert.That(changed.Findings.Select(f => f.Code), Has.Member(DataCodes.OldFacts));
        });
    }

    [Test]
    [Ignore("T3 PR 3: the definition sources come from the facts of the definition project, else the definition file, so the marks are never empty (F25). See docs/t3-findings.md.")]
    public void A_block_file_with_no_mark_of_the_definition_gives_warnings() {
        using var build = Wrong();
        build.Save(Traited, sources: []);

        Assert.That(build.Check().HasErrors, Is.False);
    }

    [Ignore("No rule check gives UMP020303 until the new AreCheck of D7 lane B. See issue 565.")]
    [Test]
    public void The_mode_Warn_gives_warnings_and_the_mode_of_the_caller_wins() {
        using var build = Wrong();
        build.Save(Traited, CheckMode.Warn);

        Assert.That(build.Check().HasErrors, Is.False);
        Assert.That(build.Check(CheckMode.Error).HasErrors, Is.True);
    }

    static SampleBuild Wrong() {
        var build = new SampleBuild("Ui", "Data");
        build.Save(Traited);
        build.Write("Ui/Screen.cs", "namespace Sample;\npublic class Screen;\n");
        build.Write("Data/Store.cs", "namespace Sample;\npublic class Store {\n    public object Make() => new Screen();\n}\n");
        var ui = build.Compile("Ui", "Ui/Screen.cs");
        build.Analyze(ui);
        build.Analyze(build.Compile("Data", [ui], "Data/Store.cs"));
        return build;
    }
}
