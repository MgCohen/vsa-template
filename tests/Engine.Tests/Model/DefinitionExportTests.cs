namespace CheckModel.Tests;

using Facts.Infrastructure;
using StateHelpers;
using Umpire.Architecture;
using Umpire.CheckModel.Export;
using Data = Umpire.CheckModel;

public sealed class DefinitionExportTests {
    static readonly Definition[] definitions = [
        new EveryFormDefinition(), new Umpire.Vsa.Definition.VsaDefinition(),
        new Umpire.Kernels.PackDefinition(new Umpire.Vsa.Definition.VsaDefinition()),
        new EngineCore.Tests.BadDefinition(), new PackVariant.Packs.Ecs.Definition.EcsDefinition(),
        new UmpireEngine.EngineDefinition(), new Spike.Charlie.Definition.CharlieDefinition(),
    ];

    [TestCaseSource(nameof(definitions))]
    public void The_parts_of_the_data_are_the_parts_of_the_definition(Definition definition) {
        var resolved = new ResolvedDefinition(definition);
        var parts = Data.Part.All(Resolve(resolved));

        Assert.That(parts.Select(p => $"{p.Name}|{p.Path}|{p.External}|{string.Join(",", p.Types.Select(t => t.FullName))}"),
            Is.EqualTo(resolved.Parts.Select(p => $"{p.Name}|{p.Path}|{p.Assembly}|{string.Join(",", p.Types.Select(t => t.FullName))}")));
    }

    [TestCaseSource(nameof(definitions))]
    public void Each_statement_of_the_data_has_the_text_of_the_definition(Definition definition) {
        var resolved = new ResolvedDefinition(definition);
        var data = Resolve(resolved);
        var compiled = resolved.Compiled;

        Assert.Multiple(() => {
            Assert.That(data.Counts.Where(c => !c.IsRequired).Select(c => c.ToString()),
                Is.EqualTo(compiled.Book.Counts.Select(c => c.ToString())));
            Assert.That(data.Counts.Where(c => c.IsRequired).Count(), Is.EqualTo(compiled.Counts.Count - compiled.Book.Counts.Count));
            Assert.That(data.Matches.Select(m => m.ToString()), Is.EqualTo(compiled.Matches.Select(m => m.Rule)));
            Assert.That(data.Traits.Select(t => t.ToString()), Is.EqualTo(compiled.Traits.Select(t => t.Rule)));
            Assert.That(data.Places, Is.Empty);
        });
    }

    [TestCaseSource(nameof(definitions))]
    public void The_options_of_each_part_of_the_data_are_the_options_of_the_compiler(Definition definition) {
        var resolved = new ResolvedDefinition(definition);
        var parts = Data.Part.All(Resolve(resolved));
        var compiled = resolved.Compiled;

        Assert.That(parts.Select(p => $"{p.Path}: {p.Options}"),
            Is.EqualTo(resolved.Root.Walk().Skip(1).Select(p => $"{p.Path}: {Options(compiled.OptionsByPart[p])}")));
    }

    [TestCaseSource(nameof(definitions))]
    public void Two_writes_of_the_data_are_the_same_text(Definition definition) {
        var first = DefinitionExport.Of(new ResolvedDefinition(definition)).Write();
        var second = DefinitionExport.Of(new ResolvedDefinition(definition)).Write();

        Assert.Multiple(() => {
            Assert.That(second, Is.EqualTo(first));
            Assert.That(first, Does.Not.Contain('\r'.ToString()));
        });
    }

    [Test]
    public void A_concept_with_no_facts_is_a_finding_and_matches_only_itself() {
        var resolved = new ResolvedDefinition(new Umpire.Vsa.Definition.VsaDefinition());

        var none = Data.DataResolve.Of(DefinitionExport.Of(resolved), new NoChains());
        var all = Data.DataResolve.Of(DefinitionExport.Of(resolved), TypeChains.Of(resolved));

        Assert.Multiple(() => {
            Assert.That(none.NoFacts, Has.Count.EqualTo(resolved.Parts.Select(p => p.Concept!.GetType()).Distinct().Count()));
            Assert.That(all.NoFacts, Is.Empty);
            Assert.That(none.Definition.Uses.Sum(u => u.Pairs.Count), Is.LessThan(all.Definition.Uses.Sum(u => u.Pairs.Count)));
        });
    }

    [Test]
    public void Each_trait_of_the_definition_API_has_a_form_as_data() {
        var traits = typeof(Trait).Assembly.GetTypes()
            .Where(t => t.IsSubclassOf(typeof(Trait)) && t.GetConstructor(Type.EmptyTypes) is not null)
            .Select(t => (Trait)Activator.CreateInstance(t)!);

        Assert.That(traits.Select(t => TraitExport.Of(t).Text), Is.EqualTo(traits.Select(t => t.ToString())));
    }

    [Test]
    public void The_check_config_has_the_severities_of_the_config_file() {
        using var temp = new TempState();
        File.WriteAllText(Path.Combine(temp.Block, ".umpireconfig"),
            "umpire.ump020101.severity = \"warning\"\numpire.max = 3\n");

        var config = Data.StateModel.Config(
            new Data.StateInput(temp.Block) { InnerBlocks = [Path.Combine(temp.Block, "Inner")] }, temp.Block, temp.State.Files);

        Assert.Multiple(() => {
            Assert.That(config.SeverityOf("UMP020101", Data.Severity.Error), Is.EqualTo(Data.Severity.Warning));
            Assert.That(config.Severities, Has.Count.EqualTo(1));
            Assert.That(config.InnerBlocks, Is.EqualTo(new[] { "Inner" }));
        });
    }

    static Data.Definition Resolve(ResolvedDefinition resolved) =>
        Data.DataResolve.Of(DefinitionJson.Read(DefinitionExport.Of(resolved).Write()), TypeChains.Of(resolved)).Definition;

    static Data.PartOptions Options(PartOptions options) => new(
        Enum.Parse<Data.Permission>(options.DefaultPermission!.Value.ToString()),
        Enum.Parse<Data.Boundary>(options.Boundary!.Value.ToString()),
        options.UseSameConcept!.Value,
        Enum.Parse<Data.Depth>(options.Depth!.Value.ToString()),
        Enum.Parse<Data.Access>(options.Access!.Value.ToString()),
        options.Required!.Value);
}
