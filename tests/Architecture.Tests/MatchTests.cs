namespace EngineCore.Tests;

using Umpire.Architecture;

public sealed class MatchTests {
    [Test]
    public void InSame_with_a_concept_that_is_not_a_group_is_an_error_of_the_definition() {
        var definition = With(tag => tag.Takes<Item>().InSame<Item>());

        Assert.That(() => new Compiler(definition),
            Throws.InvalidOperationException.With.Message.Contains("InSame<Item> needs a concept that AddGroup adds."));
    }

    [Test]
    public void InSame_with_no_Takes_is_an_error_of_the_definition() {
        var definition = With(tag => tag.InSame<Box>());

        Assert.That(() => new Compiler(definition),
            Throws.InvalidOperationException.With.Message.Contains("follows no Takes or TakenBy"));
    }

    [Test]
    public void Two_concepts_with_one_short_name_are_two_match_groups() {
        var definition = new CountDefinition(parts: box => {
            box.Add<Item>().InParentFolder();
            box.Add<Tag>().Takes<Item>();
            box.Add<Others.Tag>().Takes<Item>();
        });

        var matches = new Compiler(definition).Matches;

        Assert.That(matches.Select(m => m.Subjects.Single().Concept?.GetType()), Is.EquivalentTo(new[] { typeof(Tag), typeof(Others.Tag) }));
    }

    static CountDefinition With(Action<IPartChain> declare, Func<IPartChain, IPartChain>? add = null) => new(parts: box => {
        box.Add<Item>().And<Item.Small>().And<Tag>().InParentFolder();
        declare((add ?? (group => group.Add<Tag>()))(box));
    });
}
