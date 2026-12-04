namespace EngineCore.Tests;

using Umpire.Architecture;
using Umpire.Architecture.Blocks;
using Definition = Umpire.Architecture.Definition;

public record Room : Block {
    protected override void Define(Part part) {
        part.Add<User>();
    }

    protected override void Rules(RuleBook rules) {
        rules.For<User>().Uses<Target>();
    }
}

public record LostRoom : Block {
    protected override void Rules(RuleBook rules) {
        rules.For<Package>().Uses<Target>();
    }
}

public record StrayRoom : Block {
    protected override void Rules(RuleBook rules) {
        rules.For<Target>().Uses<User>();
    }
}

public sealed class StrayRoomDefinition : Definition {
    protected override void Define(Part block, Part kernel) {
        block.Add<Target>();
        block.Add<User>();
        block.AddGroup<StrayRoom>();
    }
}

public sealed class RoomDefinition(bool denyInRooms) : Definition {
    public Permission Decision(string fromPath, string toPath) {
        var resolved = new ResolvedDefinition(this);
        var sameGroups = resolved.Parts.Where(p => p.IsGroup).Select(p => p.Name).Distinct().ToDictionary(name => name, _ => "one");
        return resolved.ActingRule(resolved.Parts.First(p => p.Path == fromPath), sameGroups, resolved.Parts.First(p => p.Path == toPath), sameGroups)
            ?.Permission ?? resolved.Options.DefaultPermission!.Value;
    }

    protected override void Define(Part block, Part kernel) {
        block.Add<Target>();
        block.Add<User>();
        block.AddGroup<Room>();
    }

    protected override void Rules(RuleBook rules) {
        if (denyInRooms) {
            rules.For<User>().Under<Room>().Denies<Target>();
        }
    }
}

public sealed class LostRoomDefinition : Definition {
    protected override void Define(Part block, Part kernel) {
        block.Add<Target>();
        block.Add<LostRoom>();
    }
}

public sealed class ConceptRulesTests {
    [Test]
    public void A_concept_rule_holds_for_the_parts_of_its_concept() {
        var definition = new RoomDefinition(false);

        Assert.That(definition.Decision("Room/{room}/User", "Target"), Is.EqualTo(Permission.Allow));
    }

    [Test]
    public void A_concept_rule_does_not_hold_outside_its_concept() {
        var definition = new RoomDefinition(false);

        Assert.That(definition.Decision("User", "Target"), Is.EqualTo(Permission.Deny));
    }

    [Test]
    public void A_rule_of_the_architecture_wins_over_a_concept_rule() {
        var definition = new RoomDefinition(true);

        Assert.That(definition.Decision("Room/{room}/User", "Target"), Is.EqualTo(Permission.Deny));
    }

    [Test]
    public void A_concept_rule_that_names_a_concept_with_no_part_fails() {
        var error = Assert.Throws<InvalidOperationException>(() => _ = new ResolvedDefinition(new LostRoomDefinition()));

        Assert.That(error!.Message, Does.Contain("For<Package>()"));
    }

    [Test]
    public void A_concept_rule_about_a_part_outside_its_concept_names_the_implicit_filter() {
        var error = Assert.Throws<InvalidOperationException>(() => _ = new ResolvedDefinition(new StrayRoomDefinition()));

        Assert.That(error!.Message, Does.Contain("implicit Under<StrayRoom>()"));
    }
}
