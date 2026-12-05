namespace EngineCore.Tests;

using Umpire.Architecture;

public record Shelf : Concept;

public record Bin : Concept;

public record Note : Concept;

public sealed record Rack : Umpire.Architecture.Blocks.Block {
    public override string Folder => "Racks";

    protected override void Rules(RuleBook rules) {
        rules.For<User>().Outside<Rack>().Uses<Note>();
    }
}

public sealed class TreeDefinition(Action<Part> define, Action<RuleBook>? rules = null) : Definition {
    protected override void Configure(DefinitionConfig config) {
        config.Defaults.Boundary = Boundary.Closed;
    }

    protected override void Define(Part block, Part kernel) {
        define(block);
    }

    protected override void Rules(RuleBook book) {
        rules?.Invoke(book);
    }
}

public sealed class OutsideTests {
    [Test]
    public void An_outside_subject_takes_only_the_parts_that_are_not_under_the_concept() {
        var resolved = new ResolvedDefinition(new TreeDefinition(Shelves, rules => rules.For<User>().Outside<Shelf>().Uses<Note>()));

        var from = resolved.UseRules.Where(p => p.To.Is(typeof(Note))).Select(p => p.From).Distinct().ToList();

        Assert.Multiple(() => {
            Assert.That(from, Has.Count.EqualTo(1));
            Assert.That(from.Single().Parent!.Is(typeof(Bin)), Is.True);
        });
    }

    [Test]
    public void An_outside_target_takes_only_the_parts_that_are_not_under_the_concept() {
        var resolved = new ResolvedDefinition(new TreeDefinition(Shelves, rules => rules.For<Note>().Uses<User>().Outside<Shelf>()));

        var to = resolved.UseRules.Where(p => p.From.Is(typeof(Note))).Select(p => p.To).Distinct().ToList();

        Assert.Multiple(() => {
            Assert.That(to, Has.Count.EqualTo(1));
            Assert.That(to.Single().Parent!.Is(typeof(Bin)), Is.True);
        });
    }

    [Test]
    public void An_outside_filter_with_a_concept_that_is_not_a_group_is_valid() {
        var definition = new TreeDefinition(
            block => {
                block.Add<Shelf>().Add<User>();
                block.Add<User>();
                block.Add<Note>();
            },
            rules => rules.For<User>().Outside<Shelf>().Uses<Note>());

        Assert.That(new ResolvedDefinition(definition).UseRules.Count(p => p.To.Is(typeof(Note))), Is.EqualTo(1));
    }

    [Test]
    public void A_rule_whose_subject_is_all_under_the_outside_concept_names_the_subject_in_its_error() {
        var definition = new TreeDefinition(OnlyShelf, rules => rules.For<User>().Outside<Shelf>().Uses<Note>());

        Assert.That(() => new ResolvedDefinition(definition), Throws.InvalidOperationException.With.Message.Contains("the subject matches no part"));
    }

    [Test]
    public void A_count_takes_an_outside_subject() {
        var definition = new TreeDefinition(OnlyShelf, rules => rules.For<User>().Outside<Shelf>().Has<Note>().AtMost(1));

        Assert.That(() => new ResolvedDefinition(definition), Throws.InvalidOperationException.With.Message.Contains("the subject matches no part"));
    }

    [Test]
    public void A_trait_rule_takes_an_outside_subject() {
        var definition = new TreeDefinition(Shelves, rules => rules.For<User>().Outside<Shelf>().Are(Trait.Record));

        Assert.That(() => new ResolvedDefinition(definition), Throws.Nothing);
    }

    [Test]
    public void A_concept_rule_with_outside_its_own_concept_fails() {
        var definition = new TreeDefinition(block => {
            block.AddGroup<Rack>().Add<User>();
            block.Add<Note>();
        });

        Assert.That(() => new ResolvedDefinition(definition), Throws.InvalidOperationException.With.Message.Contains("has Outside<Rack>()"));
    }

    static void OnlyShelf(Part block) {
        block.AddGroup<Shelf>().Add<User>();
        block.Add<Note>();
    }

    static void Shelves(Part block) {
        block.AddGroup<Shelf>().Add<User>();
        block.AddGroup<Bin>().Add<User>();
        block.Add<Note>();
    }
}
