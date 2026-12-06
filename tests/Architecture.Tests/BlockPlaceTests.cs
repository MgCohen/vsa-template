namespace EngineCore.Tests;

using Umpire.Architecture;

public record Tool : Concept {
    public override string Folder => "Tools";
}

public record PackPlace : Concept {
    public override string Folder => "Packs";
}

public sealed class PlaceDefinition : Definition {
    protected override void Define(Part block, Part kernel) {
        var box = block.AddGroup<Box>();
        box.Add<Item>().InParentFolder();
        box.Add<Tag>();
        block.AddBlock<Tool>();
        block.AddBlockGroup<PackPlace>();
    }
}

public sealed class BlockPlaceTests {
    string block = "";

    [SetUp]
    public void CreateBlock() => block = Directory.CreateTempSubdirectory("umpire-places-").FullName;

    [TearDown]
    public void DeleteBlock() => Directory.Delete(block, recursive: true);

    [Test]
    public void A_type_in_an_inner_block_binds_to_its_place_and_not_to_the_outer_parts() {
        var bindings = Place([Fact("Tools", "Note")], Inner("Tools"));

        Assert.That(bindings.All.Single().Part.Is(typeof(Tool)), Is.True);
        Assert.That(bindings.All.Single().Part.IsBlockPlace, Is.True);
        Assert.That(bindings.Unmapped, Is.Empty);
    }

    [Test]
    public void A_type_in_a_block_of_a_block_group_binds_to_the_group_with_its_folder() {
        var bound = Place([Fact("Packs/Alpha/Kernel", "Note")], Inner("Packs/Alpha")).All.Single();

        Assert.That(bound.Part.Is(typeof(PackPlace)), Is.True);
        Assert.That(bound.Values["PackPlace"], Is.EqualTo("Alpha"));
    }

    [Test]
    public void A_type_in_an_inner_block_with_no_place_is_not_checked() {
        var bindings = Place([Fact("Other", "Note")], Inner("Other"));

        Assert.That(bindings.All, Is.Empty);
        Assert.That(bindings.Unmapped, Is.Empty);
    }

    [Test]
    public void A_type_in_a_folder_with_no_part_and_no_block_is_unmapped() {
        var bindings = Place([Fact("Other", "Note")], []);

        Assert.That(bindings.Unmapped, Has.Count.EqualTo(1));
    }

    [Test]
    public void A_block_place_takes_no_parts() {
        var error = Assert.Throws<InvalidOperationException>(() => _ = new ResolvedDefinition(new PlaceWithChild()));

        Assert.That(error!.Message, Does.Contain("Tool is the place of another block"));
    }

    static ResolvedDefinition Resolved() => new(new PlaceDefinition());

    Bindings Place(TypeFacts[] types, IReadOnlyList<string> inner) => Resolved().Place(types, block, inner);

    TypeFacts Fact(string folder, string name) =>
        new($"App.{name}", name, "App", new Source(Path.Combine(block, folder, name + ".cs"), 1), [], [], [], []);

    IReadOnlyList<string> Inner(params string[] folders) => [.. folders.Select(f => Path.Combine(block, f))];

    sealed class PlaceWithChild : Definition {
        protected override void Define(Part block, Part kernel) => block.AddBlock<Tool>().Add<Item>();
    }
}
