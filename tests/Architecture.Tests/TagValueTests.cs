namespace EngineCore.Tests;

using Umpire.Architecture;

public sealed class TagValueTests {
    [Test]
    public void The_default_of_each_tag_is_the_built_in_first_value() {
        Assert.Multiple(() => {
            Assert.That(default(Access), Is.EqualTo(Access.Public));
            Assert.That(default(Depth), Is.EqualTo(Depth.Self));
            Assert.That(default(Boundary), Is.EqualTo(Boundary.Open));
        });
    }

    [Test]
    public void Two_sets_with_the_same_tags_in_the_same_order_are_equal() {
        UseTags first = Access.Internal & Depth.Self;
        UseTags second = Access.Internal & Depth.Self;

        Assert.Multiple(() => {
            Assert.That(first, Is.EqualTo(second));
            Assert.That(Access.Internal & Depth.Self, Is.Not.EqualTo(Depth.Self & Access.Internal));
            Assert.That(default(UseTags), Is.EqualTo((UseTags)(Access?)null));
        });
    }

    [Test]
    public void A_bad_tag_name_in_a_test_case_fails_with_its_name() {
        Assert.That(() => TagName.Of<Access>("Hidden"), Throws.ArgumentException.With.Message.Contains("Access has no value Hidden"));
    }
}
