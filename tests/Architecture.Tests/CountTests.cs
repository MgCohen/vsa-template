namespace EngineCore.Tests;

using Umpire.Architecture;

public sealed class CountTests {
    [Test]
    public void A_count_with_no_limit_is_an_error_of_the_definition() {
        var definition = new CountDefinition(rules => rules.For<Box>().Has<Item>());

        Assert.That(() => new Compiler(definition),
            Throws.InvalidOperationException.With.Message.Contains("has no limit. Add AtLeast, AtMost, Exactly or OfOneKind."));
    }

    [Test]
    public void A_count_whose_subject_matches_no_part_is_an_error_of_the_definition() {
        var definition = new CountDefinition(rules => rules.For<Item>().Under<Tag>().Has<Tag>().AtLeast(1));

        Assert.That(() => new Compiler(definition),
            Throws.InvalidOperationException.With.Message.Contains("the subject matches no part of the app"));
    }
}
