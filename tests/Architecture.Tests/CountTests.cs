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

    [Test]
    public void A_self_count_of_a_base_concept_counts_each_part_of_a_subtype() {
        var definition = new CountDefinition(
            rules => rules.For<Box>().Has<Piece>(Depth.Self).AtLeast(1),
            box => box.Add<Shelf.Pieces>());

        var counted = new Compiler(definition).Counts.Single().CountedParts!.Select(part => part.Name);

        Assert.That(counted, Is.EqualTo(new[] { "Shelf.Pieces" }));
    }

    [Test]
    public void A_family_count_of_a_base_concept_with_no_nested_part_is_an_error_of_the_definition() {
        var definition = new CountDefinition(
            rules => rules.For<Box>().Has<Piece>().AtLeast(1),
            box => box.Add<Shelf.Pieces>());

        Assert.That(() => new Compiler(definition),
            Throws.InvalidOperationException.With.Message.Contains("names Piece, but the definition has no part of that concept in the app"));
    }

    [Test]
    public void A_self_count_of_a_concept_that_has_only_nested_parts_is_an_error_of_the_definition() {
        var definition = new CountDefinition(
            rules => rules.For<Box>().Has<Shelf>(Depth.Self).AtLeast(1),
            box => box.Add<Shelf.Pieces>());

        Assert.That(() => new Compiler(definition),
            Throws.InvalidOperationException.With.Message.Contains("names Shelf, but the definition has no part of that concept in the app"));
    }
}
