namespace EngineCore.Tests;

using Umpire.Architecture;
using Umpire.Architecture.Blocks;
using Umpire.Architecture.Traits;
using Definition = Umpire.Architecture.Definition;
using static EngineCore.Tests.CountDefinition;

public sealed class ContentTests {
    [TestCase("ItemHook", true)]
    [TestCase("ItemHook`1", true)]
    [TestCase("ItemA", false)]
    public void A_name_end_rule_checks_the_end_of_the_name(string name, bool fits) {
        var results = Named(item => item.NameEndsWith("Hook")).Names(Item(name));

        Assert.That(results, fits ? Is.Empty : Has.Count.EqualTo(1));
    }

    [Test]
    public void A_wrong_name_gives_the_rule_and_the_name_to_use() {
        var result = Named(item => item.NameEndsWith("Hook")).Names(Item("ItemA")).Single();

        Assert.That(result.Message, Is.EqualTo(
            "ItemA is in Item (Boxes/a), but the name of a Item type ends with Hook. Rename it to ItemAHook, or move it."));
    }

    [Test]
    public void A_name_start_rule_checks_the_start_of_the_name() {
        var definition = Named(item => item.NameStartsWith("I"));

        Assert.Multiple(() => {
            Assert.That(definition.Names(Item("IClock")), Is.Empty);
            Assert.That(definition.Names(Item("Clock")).Single().Message, Does.Contain("starts with I. Rename it to IClock"));
        });
    }

    [Test]
    public void A_name_start_rule_and_a_name_end_rule_join() {
        var definition = Named(item => item.NameStartsWith("I").NameEndsWith("Source"));

        Assert.That(definition.Names(Item("Clock")).Single().Message,
            Does.Contain("starts with I and ends with Source. Rename it to IClockSource"));
    }

    [Test]
    public void A_group_name_rule_takes_the_name_of_the_group_folder() {
        var definition = Named(item => item.NamedAfterGroup());

        Assert.Multiple(() => {
            Assert.That(definition.Names(Item("Touch", "Touch")), Is.Empty);
            Assert.That(definition.Names(Item("Taps", "Touch")).Single().Message, Does.Contain("is <group>. Rename it to Touch"));
        });
    }

    [Test]
    public void A_group_name_rule_can_have_a_suffix() {
        var definition = Named(item => item.NamedAfterGroup("Settings"));

        Assert.Multiple(() => {
            Assert.That(definition.Names(Item("TouchSettings", "Touch")), Is.Empty);
            Assert.That(definition.Names(Item("Touch", "Touch")).Single().Message,
                Does.Contain("is <group>Settings. Rename it to TouchSettings"));
        });
    }

    [Test]
    public void A_group_name_rule_can_name_its_group() {
        var definition = Named(item => item.NamedAfterGroup<Box>("Settings"));

        Assert.That(definition.Names(Item("Touch", "Touch")).Single().Message,
            Does.Contain("is <Box>Settings. Rename it to TouchSettings"));
    }

    [Test]
    public void A_group_name_rule_keeps_an_earlier_end() {
        var definition = Named(item => item.NameEndsWith("Settings").NamedAfterGroup());

        Assert.That(definition.Names(Item("TouchSettings", "Touch")), Is.Empty);
    }

    [Test]
    public void A_group_name_rule_on_a_part_with_no_group_stops_the_definition() {
        var error = Assert.Throws<InvalidOperationException>(() => _ = new ResolvedDefinition(new NoGroupDefinition()));

        Assert.That(error!.Message, Does.StartWith("Define: Item has the name rule \"is <group>\", but it is not under a group."));
    }

    [Test]
    public void A_trait_rule_fails_each_type_without_the_trait() {
        var definition = new CountDefinition(rules => rules.For<Item>().Are<Static>());

        var results = definition.Traits(Item("Plain"), Item("Tool").Tagged(new TypeTag.Static()));

        Assert.That(results.Single().Message, Is.EqualTo(
            "Plain is in Item (Boxes/a), but it is not static, so it breaks the rule \"Item types are static\". "
            + "Change the type, or move it to another part."));
    }

    [Test]
    public void A_trait_chain_needs_each_trait() {
        var definition = new CountDefinition(rules => rules.For<Item>().Are<Sealed>().And<Record>());

        var results = definition.Traits(Item("Plain").Tagged(new TypeTag.Sealed()), Item("Data").Tagged(new TypeTag.Sealed(), new TypeTag.Record()));

        Assert.That(results.Single().Message, Does.StartWith("Plain is in Item (Boxes/a), but it is not record, so it breaks"));
    }

    [Test]
    public void An_or_condition_takes_either_trait() {
        var definition = new CountDefinition(rules => rules.For<Item>().Are(Trait.Static | Trait.Enum));

        Assert.Multiple(() => {
            Assert.That(definition.Traits(Item("Color").Tagged(TypeTag.Kind.Enum)), Is.Empty);
            Assert.That(definition.Traits(Item("Plain")).Single().Rule, Is.EqualTo("Item types are static or enum"));
        });
    }

    [Test]
    public void A_not_condition_refuses_the_trait() {
        var definition = new CountDefinition(rules => rules.For<Item>().Are(!Trait.Abstract));

        Assert.Multiple(() => {
            Assert.That(definition.Traits(Item("Plain")), Is.Empty);
            Assert.That(definition.Traits(Item("Base").Tagged(new TypeTag.Abstract())).Single().Rule, Is.EqualTo("Item types are not abstract"));
        });
    }

    [Test]
    public void A_not_condition_names_the_trait_that_the_type_has() {
        var definition = new CountDefinition(rules => rules.For<Item>().Are(!Trait.Abstract));

        Assert.That(definition.Traits(Item("Base").Tagged(new TypeTag.Abstract())).Single().Message, Is.EqualTo(
            "Base is in Item (Boxes/a), but it is abstract, so it breaks the rule \"Item types are not abstract\". "
            + "Change the type, or move it to another part."));
    }

    [Test]
    public void A_mixed_condition_shows_its_groups() {
        Assert.That(((Trait.Sealed & Trait.Record) | !(Trait.Struct | Trait.Enum)).ToString(),
            Is.EqualTo("(sealed and record) or not (struct or enum)"));
    }

    [Test]
    public void The_immutable_trait_names_each_member_that_can_change() {
        var definition = new CountDefinition(rules => rules.For<Item>().Are<Immutable>());

        var results = definition.Traits(Item("Fixed"), Item("Open").Tagged(new TypeTag.Mutable(["Name", "Count"])));

        Assert.That(results.Single().Message, Does.StartWith(
            "Open is in Item (Boxes/a), but it is not immutable (Name, Count can change), so it breaks the rule \"Item types are immutable\"."));
    }

    [TestCase(true)]
    [TestCase(false)]
    public void The_immutable_trait_reads_a_nested_type_unless_another_trait_does_not(bool alone) {
        var definition = new CountDefinition(rules => rules.For<Item>().Are(alone ? Trait.Immutable : Trait.Immutable & Trait.Sealed));
        var nested = Item("Inner").Nested().Tagged(new TypeTag.Mutable(["Name"]));

        Assert.That(definition.Traits(nested), Has.Count.EqualTo(alone ? 1 : 0));
    }

    [Test]
    public void Two_instances_of_a_trait_are_equal() {
        Assert.That(Trait.Sealed, Is.EqualTo(new Sealed()));
    }

    [Test]
    public void An_interface_is_not_abstract_for_the_trait() {
        var definition = new CountDefinition(rules => rules.For<Item>().Are<Abstract>());

        Assert.That(definition.Traits(Item("IItem").Tagged(new TypeTag.Abstract(), TypeTag.Kind.Interface)), Has.Count.EqualTo(1));
    }

    [Test]
    public void A_place_rule_of_a_concept_refuses_a_place_outside_the_concept() {
        var error = Assert.Throws<InvalidOperationException>(() => _ = new ResolvedDefinition(new LooseShelfDefinition()));

        Assert.That(error!.Message, Does.StartWith("Rules of ContentTests.LooseShelf: OnlyIn<Tag>() names no part under ContentTests.LooseShelf."));
    }

    [Test]
    public void The_name_and_trait_checks_do_not_read_a_nested_type() {
        var mode = Item("Mode", "Touch").Nested().Tagged(TypeTag.Kind.Enum);
        var definition = new CountDefinition(
            rules => rules.For<Item>().Are<Static>(),
            box => box.Add<Item>().NamedAfterGroup().And<Tag>().InParentFolder());

        Assert.Multiple(() => {
            Assert.That(definition.Names(mode), Is.Empty);
            Assert.That(definition.Traits(mode), Is.Empty);
        });
    }

    static CountDefinition Named(Func<IPartChain, IPartChain> name) =>
        new(parts: box => name(box.Add<Item>()).And<Tag>().InParentFolder());

    static SourceType Item(string name, string box = "a") => Fact(name, box, typeof(ICounted));

    [AttributeUsage(AttributeTargets.All)]
    public class MarkAttribute : Attribute;

    public sealed record LooseShelf : Block {
        public override string Folder => "Shelves";

        protected override void Rules(RuleBook rules) {
            rules.Type<MarkAttribute>().OnlyIn<Tag>();
        }
    }

    public sealed record Crate : Concept {
        public override string Folder => "Crates";
    }

    sealed class LooseShelfDefinition : Definition {
        protected override void Define(Part block, Part kernel) {
            block.AddGroup<LooseShelf>().Add<Item>();
            block.AddGroup<Crate>().Add<Tag>();
        }
    }

    sealed class NoGroupDefinition : Definition {
        protected override void Define(Part block, Part kernel) {
            block.Add<Item>().NamedAfterGroup();
        }
    }
}
