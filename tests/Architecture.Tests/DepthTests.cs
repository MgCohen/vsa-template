namespace EngineCore.Tests;

using Umpire.Architecture;
using global::Tests.Shared;

public record User : Concept;

public record Target : Concept;

public record OnlyTarget : Concept {
    protected override void Configure(PartOptions defaults) {
        defaults.Depth = Depth.Self;
    }
}

public record WideTarget : Concept {
    protected override void Configure(PartOptions defaults) {
        defaults.Depth = Depth.WithChildren;
    }
}

public record TargetChild : Concept;

public sealed class DepthDefinition<TTarget>(Depth options, Depth? method) : Definition where TTarget : Concept, new() {
    public bool UserUsesTheChild => new ResolvedDefinition(this).UseRules.Any(p => p.From.Is(typeof(User)) && p.To.Is(typeof(TargetChild)));

    protected override void Configure(DefinitionConfig config) {
        config.Defaults.Depth = options;
    }

    protected override void Define(Part block, Part kernel) {
        block.Add<User>();
        block.Add<TTarget>().Add<TargetChild>();
    }

    protected override void Rules(RuleBook rules) {
        rules.For<User>().Uses<TTarget>(method);
    }
}

public sealed class DepthTests {
    [TestCase("WithChildren", ExpectedResult = true)]
    [TestCase("Self", ExpectedResult = false)]
    public bool With_no_other_reach_the_options_decide(string options) {
        return new DepthDefinition<Target>(OptionValue.Of<Depth>(options), null).UserUsesTheChild;
    }

    [TestCase("WithChildren", ExpectedResult = false)]
    public bool The_layer_body_wins_over_the_options_Only(string options) {
        return new DepthDefinition<OnlyTarget>(OptionValue.Of<Depth>(options), null).UserUsesTheChild;
    }

    [TestCase("Self", ExpectedResult = true)]
    public bool The_layer_body_wins_over_the_options_WithChildren(string options) {
        return new DepthDefinition<WideTarget>(OptionValue.Of<Depth>(options), null).UserUsesTheChild;
    }

    [Test]
    public void The_method_parameter_wins_over_the_layer_body() {
        Assert.That(new DepthDefinition<OnlyTarget>(Depth.Self, Depth.WithChildren).UserUsesTheChild, Is.True);
        Assert.That(new DepthDefinition<WideTarget>(Depth.WithChildren, Depth.Self).UserUsesTheChild, Is.False);
    }
}
