namespace EngineCore.Tests;

using Umpire.Architecture;

public sealed class UseTagsTests {
    [Test]
    public void Tags_of_two_keys_joined_with_and_both_apply() {
        var definition = Uses(Access.Internal & Depth.Self);

        Assert.That(AccessOf(definition), Is.EqualTo(Access.Internal));
    }

    [Test]
    public void Two_values_of_one_key_are_a_normal_set_and_the_last_value_applies() {
        var definition = Uses(Access.Internal & Access.Public);

        Assert.That(AccessOf(definition), Is.EqualTo(Access.Public));
    }

    [Test]
    public void The_text_of_a_rule_names_all_tags_in_the_order_access_depth_boundary() {
        var rules = new List<string>();
        var definition = new InlineDefinition(Parts, book => rules.Add(book.For<User>().Uses<OpenTarget>(Boundary.Open & Access.Internal & Depth.Self).ToString()));

        _ = new ResolvedDefinition(definition);

        Assert.That(rules.Single(), Is.EqualTo("User uses OpenTarget(Internal, Self, Open)"));
    }

    [Test]
    public void A_subject_takes_two_depths() {
        var definition = new InlineDefinition(Parts, book => book.For<User>(Depth.Self & Depth.WithChildren).Uses<OpenTarget>());

        Assert.That(() => new ResolvedDefinition(definition), Throws.Nothing);
    }

    [Test]
    public void A_subject_with_an_access_fails() {
        var definition = new InlineDefinition(Parts, book => book.For<User>(Access.Internal).Uses<OpenTarget>());

        Assert.That(() => new ResolvedDefinition(definition), Throws.InvalidOperationException.With.Message.Contains("takes only a Depth"));
    }

    [Test]
    public void A_place_with_a_boundary_fails() {
        var definition = new InlineDefinition(Parts, book => book.Type<ObsoleteAttribute>().OnlyIn<User>(Boundary.Open));

        Assert.That(() => new ResolvedDefinition(definition), Throws.InvalidOperationException.With.Message.Contains("takes only a Depth"));
    }

    static void Parts(Part block) {
        block.Add<User>();
        block.Add<OpenTarget>();
    }

    static InlineDefinition Uses(UseTags tags) => new(Parts, book => book.For<User>().Uses<OpenTarget>(tags));

    static Access AccessOf(InlineDefinition definition) =>
        new ResolvedDefinition(definition).UseRules.Single(p => p.From.Is(typeof(User)) && p.To.Is(typeof(OpenTarget))).Access;
}
