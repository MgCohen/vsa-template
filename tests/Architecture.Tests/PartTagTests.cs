namespace EngineCore.Tests;

using Umpire.Architecture;

public record ClosedNote : Concept {
    protected override void Configure(PartOptions defaults) {
        defaults.Boundary = Boundary.Closed;
    }
}

public record OwnNote : Concept {
    protected override void Configure(PartOptions defaults) {
        defaults.Depth = Depth.Self;
    }
}

public sealed class PartTagTests {
    [TestCase(true, ExpectedResult = "Open")]
    [TestCase(false, ExpectedResult = "Closed")]
    public string A_part_with_withChildren_gives_its_tags_to_the_parts_below(bool withChildren) {
        var tags = withChildren ? Boundary.Open & Depth.WithChildren : (UseTags)Boundary.Open;
        var resolved = new ResolvedDefinition(new TreeDefinition(block => block.AddGroup<Shelf>(tags).Add<Note>().Add<User>()));

        return resolved.OptionsOf(Find<User>(resolved)).Boundary.ToString()!;
    }

    [Test]
    public void The_own_tag_of_a_child_wins_over_the_tag_of_the_parent() {
        var resolved = new ResolvedDefinition(new TreeDefinition(
            block => block.AddGroup<Shelf>(Boundary.Open & Depth.WithChildren).AddGroup<Bin>(Boundary.Closed).Add<User>()));

        Assert.Multiple(() => {
            Assert.That(resolved.OptionsOf(Find<Bin>(resolved)).Boundary, Is.EqualTo(Boundary.Closed));
            Assert.That(resolved.OptionsOf(Find<User>(resolved)).Boundary, Is.EqualTo(Boundary.Open));
        });
    }

    [Test]
    public void The_tag_of_the_parent_wins_over_the_concept_body() {
        var resolved = new ResolvedDefinition(new TreeDefinition(block => block.AddGroup<Shelf>(Boundary.Open & Depth.WithChildren).Add<ClosedNote>()));

        Assert.That(resolved.OptionsOf(Find<ClosedNote>(resolved)).Boundary, Is.EqualTo(Boundary.Open));
    }

    [Test]
    public void A_parent_with_withChildren_gives_the_tags_that_it_got_from_its_own_parent() {
        var resolved = new ResolvedDefinition(new TreeDefinition(
            block => block.AddGroup<Shelf>(Boundary.Open & Depth.WithChildren).AddGroup<Bin>(Access.Internal & Depth.WithChildren).Add<User>()));

        var options = resolved.OptionsOf(Find<User>(resolved));

        Assert.Multiple(() => {
            Assert.That(options.Boundary, Is.EqualTo(Boundary.Open));
            Assert.That(options.Access, Is.EqualTo(Access.Internal));
        });
    }

    [Test]
    public void The_depth_withChildren_of_the_parent_is_also_given_and_wins_over_the_concept_body() {
        var resolved = new ResolvedDefinition(new TreeDefinition(block => block.AddGroup<Shelf>(Boundary.Open & Depth.WithChildren).Add<OwnNote>()));

        Assert.That(resolved.OptionsOf(Find<OwnNote>(resolved)).Depth, Is.EqualTo(Depth.WithChildren));
    }

    static Part Find<T>(ResolvedDefinition resolved) => resolved.Root.Walk().Single(p => p.Is(typeof(T)));
}
