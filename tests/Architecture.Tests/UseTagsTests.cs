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

    [TestCase("WithChildren", "Self", ExpectedResult = false)]
    [TestCase("Self", "WithChildren", ExpectedResult = true)]
    public bool A_subject_takes_two_depths_and_the_last_depth_applies(string first, string last) {
        var definition = new InlineDefinition(
            block => {
                block.Add<User>().Add<Child>();
                block.Add<OpenTarget>();
            },
            book => book.For<User>(TagName.Of<Depth>(first) & TagName.Of<Depth>(last)).Uses<OpenTarget>());

        return new ResolvedDefinition(definition).UseRules.Any(p => p.From.Is(typeof(Child)) && p.To.Is(typeof(OpenTarget)));
    }

    [Test]
    public void A_second_subject_with_an_access_fails() {
        var definition = new InlineDefinition(Parts, book => book.For<User>().And<OpenTarget>(Access.Internal).Uses<OpenTarget>());

        Assert.That(() => new ResolvedDefinition(definition), Throws.InvalidOperationException.With.Message.Contains("takes only a Depth"));
    }

    [Test]
    public void A_second_target_takes_an_access() {
        var definition = new InlineDefinition(
            block => {
                block.Add<User>();
                block.Add<OpenTarget>();
                block.Add<Child>();
            },
            book => book.For<User>().Uses<Child>().And<OpenTarget>(Access.Internal));

        Assert.That(AccessOf(definition), Is.EqualTo(Access.Internal));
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
