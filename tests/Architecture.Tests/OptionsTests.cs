namespace EngineCore.Tests;

using Umpire.Architecture;
using global::Tests.Shared;

public record ClosedPackage : Concept {
    protected override void Configure(PartOptions defaults) {
        defaults.Boundary = Boundary.Closed;
    }
}

public record OpenConcept : Concept {
    protected override void Configure(PartOptions defaults) {
        defaults.DefaultPermission = Permission.Allow;
    }
}

public record SameConceptConcept : Concept {
    protected override void Configure(PartOptions defaults) {
        defaults.SameConcept = SameConcept.Uses;
    }
}

public sealed class OptionsDefinition(Boundary? architecture, bool closedConcept, Boundary? part) : Definition {
    public Permission MayUse() {
        var resolved = new ResolvedDefinition(this);
        var user = resolved.Parts.Single(p => p.Is(typeof(User)));
        var target = resolved.Parts.Single(p => p.Is(typeof(Target)));
        return resolved.DecisionFor(
            user, new Dictionary<string, string> { [GroupName] = "a" },
            target, new Dictionary<string, string> { [GroupName] = "b" }).Permission;
    }

    string GroupName => closedConcept ? nameof(ClosedPackage) : nameof(Package);

    protected override void Configure(DefinitionConfig config) {
        config.Defaults.Boundary = architecture;
    }

    protected override void Define(Part block, Part kernel) {
        var group = closedConcept ? Group<ClosedPackage>(block) : Group<Package>(block);
        group.Add<Target>().And<User>();
    }

    protected override void Rules(RuleBook rules) {
        rules.For<User>().Uses<Target>();
    }

    IPartChain Group<T>(Part block) where T : Concept, new() =>
        part is { } boundary ? block.AddGroup<T>(boundary) : block.AddGroup<T>();
}

public sealed class EmptyDefinition : Definition {
    protected override void Define(Part block, Part kernel) { }
}

public sealed class OptionsTests {
    static readonly Dictionary<string, string> NoValues = [];

    [TestCase(null, false, null, "Allow")]
    [TestCase("Closed", false, null, "Deny")]
    [TestCase("Open", true, null, "Deny")]
    [TestCase("Closed", true, "Open", "Allow")]
    public void Each_value_comes_from_the_part_then_the_concept_then_the_architecture_then_the_built_in_options(
        string? architecture, bool closedConcept, string? part, string expected) {
        var definition = new OptionsDefinition(
            OptionValue.OrNull<Boundary>(architecture), closedConcept, OptionValue.OrNull<Boundary>(part));

        Assert.That(definition.MayUse(), Is.EqualTo(OptionValue.Of<Permission>(expected)));
    }

    [Test]
    public void An_architecture_that_sets_no_value_has_the_built_in_options() {
        var options = new ResolvedDefinition(new EmptyDefinition()).Options;
        var builtIn = PartOptions.BuiltIn;

        Assert.That(
            new object?[] {
                options.DefaultPermission, options.Boundary, options.SameConcept, options.Depth, options.Access, options.Presence,
            },
            Is.EqualTo(new object?[] {
                builtIn.DefaultPermission, builtIn.Boundary, builtIn.SameConcept, builtIn.Depth, builtIn.Access, builtIn.Presence,
            }));
    }

    [TestCase(typeof(User), typeof(OpenConcept), "Allow")]
    [TestCase(typeof(User), typeof(Target), "Deny")]
    [TestCase(typeof(OpenConcept), typeof(Target), "Deny")]
    public void The_default_permission_of_a_use_comes_from_the_target(Type user, Type target, string expected) {
        var resolved = new ResolvedDefinition(new InlineDefinition(block => {
            block.Add<User>();
            block.Add<OpenConcept>();
            block.Add<Target>();
        }));
        var from = resolved.Parts.Single(p => p.Is(user));
        var to = resolved.Parts.Single(p => p.Is(target));

        var decision = resolved.DecisionFor(from, NoValues, to, NoValues);

        Assert.That(decision.Rule, Is.Null);
        Assert.That(decision.Permission, Is.EqualTo(OptionValue.Of<Permission>(expected)));
    }

    [TestCase(typeof(SameConceptConcept), "Allow")]
    [TestCase(typeof(Target), "Deny")]
    public void A_concept_that_sets_SameConcept_lets_its_parts_use_each_other(Type concept, string expected) {
        var resolved = new ResolvedDefinition(new InlineDefinition(block => block.AddGroup<Package>().Add<SameConceptConcept>().And<Target>()));
        var part = resolved.Parts.Single(p => p.Is(concept));

        var decision = resolved.DecisionFor(part, Package("a"), part, Package("b"));

        Assert.That(decision.Permission, Is.EqualTo(OptionValue.Of<Permission>(expected)));
    }

    static Dictionary<string, string> Package(string name) => new() { [nameof(EngineCore.Tests.Package)] = name };
}
