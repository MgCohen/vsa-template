namespace EngineCore.Tests;

using Umpire.Architecture;
using Umpire.Architecture.Blocks;
using Definition = Umpire.Architecture.Definition;

public class OwnerDefinition : Definition {
    protected override void Define(Part root, Part kernel) {
        root.Add<Nested>();
    }

    public record Nested : Concept;

    public record Free : Concept {
        public override IReadOnlyList<Type>? OwnedBy => [];
    }

    public record Shelf : Block {
        public override IReadOnlyList<Type>? OwnedBy => [];

        protected override void Define(Part part) {
            part.Add<Nested>();
        }
    }
}

public sealed class DerivedOwnerDefinition : OwnerDefinition;

public sealed class OtherDefinition(Action<Part> define) : Definition {
    protected override void Define(Part root, Part kernel) {
        define(root);
    }
}

public record ByInterface : Concept, IOwnedBy<OwnerDefinition>;

public record ByRecord : Concept<OwnerDefinition>;

public record ByList : Concept {
    public override IReadOnlyList<Type>? OwnedBy => [typeof(OwnerDefinition)];
}

public record ByNoDefinition : Concept {
    public override IReadOnlyList<Type>? OwnedBy => [typeof(string)];
}

public record Shared : Concept;

public sealed class OwnershipTests {
    [Test]
    public void The_owner_places_a_concept_that_is_nested_in_it() {
        Assert.DoesNotThrow(() => _ = new ResolvedDefinition(new OwnerDefinition()));
    }

    [Test]
    public void An_architecture_that_derives_from_the_owner_places_a_nested_concept() {
        Assert.That(new ResolvedDefinition(new DerivedOwnerDefinition()).Parts.WithoutRoots().Select(p => p.Name),
            Is.EqualTo(new[] { "OwnerDefinition.Nested" }));
    }

    [Test]
    public void Another_architecture_cannot_place_a_nested_concept() {
        var error = Refused(root => root.Add<OwnerDefinition.Nested>());

        Assert.That(error.Message, Does.Contain("OwnerDefinition.Nested belongs to OwnerDefinition"));
    }

    [TestCase(typeof(ByInterface))]
    [TestCase(typeof(ByRecord))]
    [TestCase(typeof(ByList))]
    public void Another_architecture_cannot_place_a_concept_with_a_declared_owner(Type concept) {
        var error = Refused(root => AddOf(root, concept));

        Assert.That(error.Message, Does.Contain("belongs to OwnerDefinition"));
    }

    [Test]
    public void An_empty_OwnedBy_lets_each_architecture_place_a_nested_concept() {
        Assert.DoesNotThrow(() => _ = new ResolvedDefinition(new OtherDefinition(root => root.Add<OwnerDefinition.Free>())));
    }

    [Test]
    public void A_top_level_concept_with_no_owner_is_shared() {
        Assert.DoesNotThrow(() => _ = new ResolvedDefinition(new OtherDefinition(root => root.Add<Shared>())));
    }

    [Test]
    public void A_block_body_adds_the_concepts_of_its_home_in_another_architecture() {
        var resolved = new ResolvedDefinition(new OtherDefinition(root => root.Add<OwnerDefinition.Shelf>()));

        Assert.That(resolved.Parts.WithoutRoots().Select(p => p.Name), Is.EqualTo(new[] { "OwnerDefinition.Shelf", "OwnerDefinition.Nested" }));
    }

    [Test]
    public void An_owner_that_is_not_an_architecture_is_an_error() {
        var error = Refused(root => root.Add<ByNoDefinition>());

        Assert.That(error.Message, Does.Contain("String is not a Definition"));
    }

    static InvalidOperationException Refused(Action<Part> define) =>
        Assert.Throws<InvalidOperationException>(() => _ = new ResolvedDefinition(new OtherDefinition(define)))!;

    static void AddOf(Part root, Type concept) {
        if (concept == typeof(ByInterface)) {
            root.Add<ByInterface>();
        } else if (concept == typeof(ByRecord)) {
            root.Add<ByRecord>();
        } else {
            root.Add<ByList>();
        }
    }
}
