namespace EngineCore.Tests;

using Umpire.Architecture;
using static EngineCore.Tests.CountDefinition;

public sealed class MatchTests {
    static readonly TypeFacts ItemA = Fact("ItemA", "a", typeof(ICounted));
    static readonly TypeFacts ItemB = Fact("ItemB", "b", typeof(ICounted));

    static CountDefinition TagsTakeItemsInTheirBox => With(tag => tag.Takes<Item>().InSame<Box>());

    static CountDefinition ItemsTakenByTags => With(item => item.TakenBy<Tag>(), add: box => box.Add<Item>());

    [Test]
    public void A_type_argument_in_the_same_instance_passes() {
        var tag = Fact("TagA", "a", typeof(ITagged), ItemA.FullName);

        Assert.That(TagsTakeItemsInTheirBox.Matches(ItemA, tag), Is.Empty);
    }

    [Test]
    public void A_type_argument_in_another_instance_fails_at_the_subject() {
        var tag = Fact("TagA", "a", typeof(ITagged), ItemB.FullName);

        var result = TagsTakeItemsInTheirBox.Matches(ItemB, tag).Single();

        Assert.That(result.File, Is.EqualTo("Boxes/a/TagA.cs"));
        Assert.That(result.Severity, Is.EqualTo(Umpire.CheckModel.Severity.Error));
        Assert.That(result.Text, Does.StartWith("TagA in Tag (Boxes/a) takes ItemB in Item (Boxes/b): "
            + "the rule \"Tag takes Item in same Box\" needs both in one Box."));
    }

    [Test]
    public void A_static_class_is_not_a_subject() {
        var helper = Fact("TagTools", "a", typeof(ITagged)) with { IsStatic = true };

        Assert.That(TagsTakeItemsInTheirBox.Matches(ItemA, helper), Is.Empty);
    }

    [Test]
    public void A_subject_with_no_type_argument_of_the_concept_fails() {
        var tag = Fact("TagA", "a", typeof(ITagged));

        var result = TagsTakeItemsInTheirBox.Matches(ItemA, tag).Single();

        Assert.That(result.File, Is.EqualTo("Boxes/a/TagA.cs"));
        Assert.That(result.Text, Does.StartWith("TagA matches Tag by its base type, but takes no Item."));
    }

    [Test]
    public void Takes_with_no_InSame_needs_only_a_type_argument_of_the_concept() {
        var definition = With(tag => tag.Takes<Item>());
        var tag = Fact("TagA", "a", typeof(ITagged), ItemB.FullName);

        Assert.That(definition.Matches(ItemB, tag), Is.Empty);
    }

    [Test]
    public void InSame_with_a_concept_that_is_not_a_group_is_an_error_of_the_definition() {
        var definition = With(tag => tag.Takes<Item>().InSame<Item>());

        Assert.That(() => definition.Matches(ItemA),
            Throws.InvalidOperationException.With.Message.Contains("InSame<Item> needs a concept that AddGroup adds."));
    }

    [Test]
    public void TakenBy_passes_a_type_that_a_type_of_the_concept_takes() {
        var tag = Fact("TagA", "a", typeof(ITagged), ItemA.FullName);

        Assert.That(ItemsTakenByTags.Matches(ItemA, tag), Is.Empty);
    }

    [Test]
    public void TakenBy_fails_a_type_that_no_type_of_the_concept_takes() {
        var result = ItemsTakenByTags.Matches(ItemA).Single();

        Assert.That(result.File, Is.EqualTo("Boxes/a/ItemA.cs"));
        Assert.That(result.Text, Does.StartWith("ItemA matches Item by its base type, but no Tag takes it."));
    }

    [Test]
    public void TakenBy_InSame_fails_at_each_taker_in_another_instance() {
        var definition = With(item => item.TakenBy<Tag>().InSame<Box>(), add: box => box.Add<Item>());
        var tagA = Fact("TagA", "a", typeof(ITagged), ItemA.FullName);
        var tagB = Fact("TagB", "b", typeof(ITagged), ItemA.FullName);

        var result = definition.Matches(ItemA, tagA, tagB).Single();

        Assert.That(result.Text, Does.StartWith("ItemA in Item (Boxes/a) is taken by TagB in Tag (Boxes/b): "));
    }

    [Test]
    public void TakenBy_of_a_runtime_type_binds_the_taken_type_to_the_part() {
        var definition = new CountDefinition(
            rules => rules.For<Box>(Depth.Self).HasTypes<object>().AtMost(1),
            box => box.Add<Item>().InParentFolder().TakenBy<ITagged>());
        var item = Fact("ItemA", "a");
        var tag = Fact("TagA", "a", typeof(ITagged), item.FullName);

        Assert.That(definition.Counts(item, tag), Is.Empty);
    }

    [Test]
    public void A_type_that_no_taker_takes_stays_in_the_parent_part() {
        var definition = new CountDefinition(
            rules => rules.For<Box>(Depth.Self).HasTypes<object>().AtMost(1),
            box => box.Add<Item>().InParentFolder().TakenBy<ITagged>());
        var item = Fact("ItemA", "a");
        var tag = Fact("TagA", "a", typeof(ITagged));

        Assert.That(definition.Counts(item, tag), Has.Count.EqualTo(1));
    }

    [Test]
    public void InSame_with_no_Takes_is_an_error_of_the_definition() {
        var definition = With(tag => tag.InSame<Box>());

        Assert.That(() => definition.Matches(ItemA),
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

    static CountDefinition With(Action<PartGroup> declare, Func<PartGroup, PartGroup>? add = null) => new(parts: box => {
        box.Add<Item>().And<Item.Small>().And<Tag>().InParentFolder();
        declare((add ?? (group => group.Add<Tag>()))(box));
    });
}
