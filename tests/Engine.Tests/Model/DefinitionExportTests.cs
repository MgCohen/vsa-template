namespace CheckModel.Tests;

using Facts.Infrastructure;
using StateHelpers;
using Umpire.Architecture;
using Umpire.CheckModel.Export;
using Data = Umpire.CheckModel;

public sealed class DefinitionExportTests {
    internal static readonly Definition[] Definitions = [
        new EveryFormDefinition(), new Umpire.Vsa.Definition.VsaDefinition(),
        new Umpire.Kernels.PackDefinition(new Umpire.Vsa.Definition.VsaDefinition()),
        new EngineCore.Tests.BadDefinition(), new PackVariant.Packs.Ecs.Definition.EcsDefinition(),
        new UmpireEngine.EngineDefinition(), new Spike.Charlie.Definition.CharlieDefinition(), new OutsideDefinition(),
    ];

    [TestCaseSource(nameof(Definitions))]
    public void Each_decision_of_the_data_is_the_decision_of_the_definition(Definition definition) {
        var resolved = new ResolvedDefinition(definition);
        var data = Data.DefinitionData.Read(DefinitionExport.Of(resolved).Write());
        var tree = Data.PartTree.Of(data, TypeChains.Of(resolved));
        var parts = tree.Parts;
        var selector = new Data.Selector(data, parts, tree.Bases, new Data.Map([], _ => null));
        var uses = selector.Rules().Where(rule => rule.Verb is Data.UseVerb).Select(rule => rule.As<Data.UseVerb>()).ToList();
        var decisions = new Data.Decisions(selector, parts, uses);
        var positions = resolved.Parts.Select((part, i) => KeyValuePair.Create(part, i)).ToDictionary();

        var different = new List<string>();
        foreach (var from in resolved.Parts) {
            foreach (var to in resolved.Parts) {
                foreach (var values in Scenarios(from, to)) {
                    var expected = resolved.DecisionFor(from, values.From, to, values.To);
                    var actual = decisions.Of(parts[positions[from]], values.From, parts[positions[to]], values.To);
                    if (Text(expected) != Text(actual)) {
                        different.Add($"{from.Path} -> {to.Path}: {Text(expected)}, not {Text(actual)}");
                    }
                }
            }
        }

        Assert.That(different, Is.Empty);
    }

    [TestCaseSource(nameof(Definitions))]
    public void The_parts_of_the_data_are_the_parts_of_the_definition(Definition definition) {
        var resolved = new ResolvedDefinition(definition);
        var parts = Tree(resolved).Parts;

        Assert.That(parts.Select(p => $"{p.Name}|{p.Path}|{p.External}|{string.Join(",", p.Types.Select(t => t.FullName))}"),
            Is.EqualTo(resolved.Parts.Select(p => $"{p.Name}|{p.Path}|{p.Assembly}|{string.Join(",", p.Types.Select(t => t.FullName))}")));
    }

    [TestCaseSource(nameof(Definitions))]
    public void Each_statement_of_the_data_has_the_text_and_subjects_of_the_definition(Definition definition) {
        var resolved = new ResolvedDefinition(definition);
        var tree = Tree(resolved);
        var selector = Selector(resolved, tree);
        var compiled = resolved.Compiled;
        var position = resolved.Parts.Select((part, i) => KeyValuePair.Create(part, i)).ToDictionary();
        var rules = selector.Rules();
        var matches = selector.Matches();

        Assert.Multiple(() => {
            Assert.That(Texts<Data.UseVerb>(rules), Is.EqualTo(compiled.Book.Statements.OfType<Rule>().Select(r => r.ToString())));
            Assert.That(Texts<Data.ICountVerb>(rules), Is.EqualTo(compiled.Book.Counts.Select(c => c.ToString())));
            Assert.That(Data.CountHandler.Required(selector, tree.Parts).Count(), Is.EqualTo(compiled.Counts.Count - compiled.Book.Counts.Count));
            Assert.That(Texts<Data.AreVerb>(rules), Is.EqualTo(compiled.Traits.Select(t => t.Rule)));
            Assert.That(matches.Select(m => m.Text), Is.EqualTo(compiled.Matches.Select(m => m.Rule)));
            Assert.That(matches.Select(m => string.Join(",", m.Subjects.Parts.Select(p => p.Position).Order())),
                Is.EqualTo(compiled.Matches.Select(m => string.Join(",", m.Subjects.Select(p => position[p]).Distinct().Order()))));
        });
    }

    [TestCaseSource(nameof(Definitions))]
    public void The_options_of_each_part_of_the_data_are_the_options_of_the_compiler(Definition definition) {
        var resolved = new ResolvedDefinition(definition);
        var parts = Tree(resolved).Parts;
        var compiled = resolved.Compiled;

        Assert.That(parts.Select(p => $"{p.Path}: {p.Options}"),
            Is.EqualTo(resolved.Root.Walk().Skip(1).Select(p => $"{p.Path}: {Options(compiled.OptionsByPart[p])}")));
    }

    [TestCaseSource(nameof(Definitions))]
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

        var data = DefinitionExport.Of(resolved);
        var none = Data.PartTree.Of(data, new NoChains());
        var all = Data.PartTree.Of(data, TypeChains.Of(resolved));

        Assert.Multiple(() => {
            Assert.That(none.NoFacts, Has.Count.EqualTo(resolved.Parts.Select(p => p.Concept!.GetType()).Distinct().Count()));
            Assert.That(all.NoFacts, Is.Empty);
            Assert.That(Pairs(Selector(resolved, none)), Is.LessThan(Pairs(Selector(resolved, all))));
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

    static Data.PartTree Tree(ResolvedDefinition resolved) =>
        Data.PartTree.Of(Data.DefinitionData.Read(DefinitionExport.Of(resolved).Write()), TypeChains.Of(resolved));

    static Data.Selector Selector(ResolvedDefinition resolved, Data.PartTree tree) =>
        new(Data.DefinitionData.Read(DefinitionExport.Of(resolved).Write()), tree.Parts, tree.Bases, new Data.Map([], _ => null));

    static IEnumerable<string> Texts<TVerb>(IReadOnlyList<Data.LoadedRule> rules) => rules.Where(r => r.Verb is TVerb).Select(r => r.Text);

    static int Pairs(Data.Selector selector) =>
        selector.Rules().Where(r => r.Verb is Data.UseVerb).Sum(r => r.Subjects.Parts.Count * r.Targets!.Parts.Count);

    static Data.PartOptions Options(PartOptions options) => new(
        Enum.Parse<Data.Permission>(options.DefaultPermission!.Value.ToString()),
        Enum.Parse<Data.Boundary>(options.Boundary!.Value.ToString()),
        options.UseSameConcept!.Value,
        Enum.Parse<Data.Depth>(options.Depth!.Value.ToString()),
        Enum.Parse<Data.Access>(options.Access!.Value.ToString()),
        options.Required!.Value);

    static string Text(Decision decision) =>
        $"{decision.Permission} by {decision.Rule?.Text} at {decision.Rule?.Access}";

    static string Text(Data.Decision decision) => $"{decision.Permission} by {decision.Rule} at {decision.Access}";

    static IEnumerable<Scenario> Scenarios(Part from, Part to) {
        var fromValues = from.Groups.ToDictionary(g => g.Name, _ => "a");
        return Values([.. to.Groups]).Select(toValues => new Scenario(fromValues, toValues));
    }

    static IEnumerable<Dictionary<string, string>> Values(IReadOnlyList<Part> groups) {
        IEnumerable<Dictionary<string, string>> all = [[]];
        foreach (var group in groups) {
            all = all.SelectMany(values => new[] { "a", "b" }.Select(v => new Dictionary<string, string>(values) { [group.Name] = v }));
        }
        return all;
    }

    sealed record Scenario(Dictionary<string, string> From, Dictionary<string, string> To);
}
