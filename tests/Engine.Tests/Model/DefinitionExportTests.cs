namespace CheckModel.Tests;

using Operations.Domain.Shared;
using StateHelpers;
using Umpire.Architecture;
using Umpire.CheckModel.Export;
using Data = Umpire.CheckModel;

[Parallelizable(ParallelScope.Self)]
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
        var parts = Data.Parts.Of(Read(resolved), TypeChains.Of(resolved));

        Assert.That(parts.Select(p => $"{p.Name}|{p.Path}|{p.External}|{string.Join(",", p.Types.Select(t => t.FullName))}"),
            Is.EqualTo(resolved.Parts.Select(p => $"{p.Name}|{p.Path}|{p.Assembly}|{string.Join(",", p.Types.Select(t => t.FullName))}")));
    }

    [TestCaseSource(nameof(definitions))]
    public void Each_are_rule_of_the_data_has_the_text_of_the_definition(Definition definition) {
        var resolved = new ResolvedDefinition(definition);
        var data = Read(resolved);
        var traits = data.Rules.Where(r => r.Verb is Data.AreVerb)
            .Select(r => $"{Data.AreCheck.Text(data, r.Selection)} types are {((Data.AreVerb)r.Verb).Trait}");

        Assert.That(traits, Is.EqualTo(resolved.Compiled.Traits.Select(t => t.Rule)));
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
    public void A_concept_with_no_facts_is_a_finding() {
        var resolved = new ResolvedDefinition(new Umpire.Vsa.Definition.VsaDefinition());

        var none = Data.Parts.NoFacts(DefinitionExport.Of(resolved), new NoChains());
        var all = Data.Parts.NoFacts(DefinitionExport.Of(resolved), TypeChains.Of(resolved));

        Assert.Multiple(() => {
            Assert.That(none, Has.Count.EqualTo(resolved.Parts.Select(p => p.Concept!.GetType()).Distinct().Count()));
            Assert.That(all, Is.Empty);
        });
    }

    [Test]
    public void Each_trait_of_the_definition_API_has_a_form_as_data() {
        var traits = typeof(Trait).Assembly.GetTypes()
            .Where(t => t.IsSubclassOf(typeof(Trait)) && t.GetConstructor(Type.EmptyTypes) is not null)
            .Select(t => (Trait)Activator.CreateInstance(t)!);

        Assert.That(traits.ToDictionary(t => t.GetType().Name, t => t.Terms.Text), Is.EquivalentTo(new Dictionary<string, string> {
            ["Static"] = "static",
            ["Abstract"] = "abstract",
            ["Sealed"] = "sealed",
            ["Record"] = "record",
            ["Struct"] = "struct",
            ["Interface"] = "interface",
            ["Enum"] = "enum",
            ["Delegate"] = "delegate",
            ["Immutable"] = "immutable",
        }));
    }

    [Test]
    public void The_check_config_has_the_severities_of_the_config_file() {
        using var temp = new TempState();
        File.WriteAllText(Path.Combine(temp.Block, ".umpireconfig"),
            "umpire.ump020101.severity = \"warning\"\numpire.max = 3\n");

        var config = Data.StateModel.Config(
            new Data.StateInput(temp.Block) { InnerBlocks = [Path.Combine(temp.Block, "Inner")] }, temp.Block, temp.State.Files);

        Assert.Multiple(() => {
            Assert.That(config.SeverityOf("UMP020101", FindingSeverity.Error), Is.EqualTo(FindingSeverity.Warning));
            Assert.That(config.Severities, Has.Count.EqualTo(1));
            Assert.That(config.InnerBlocks, Is.EqualTo(new[] { "Inner" }));
        });
    }

    static Data.DefinitionData Read(ResolvedDefinition resolved) =>
        DefinitionJson.Read(DefinitionExport.Of(resolved).Write());
}
