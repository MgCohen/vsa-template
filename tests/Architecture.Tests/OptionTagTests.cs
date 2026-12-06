namespace EngineCore.Tests;

using Umpire.Architecture;

public sealed class OptionTagTests {
    static readonly TagTypes types = TagTypes.Scan([typeof(PartOption).Assembly]);

    [Test]
    public void Each_option_value_has_its_owner_and_member_name() {
        var names = new PartOption[] {
            Access.Internal, Access.Public, Depth.Self, Depth.WithChildren, Boundary.Open, Boundary.Closed,
            Permission.Allow, Permission.Deny, SameConcept.Uses,
            SameConcept.Ignores, Presence.Required, Presence.Optional,
        }.Select(types.Name);

        Assert.That(names, Is.EqualTo(new[] {
            "access:internal", "access:public", "depth:self", "depth:with-children", "boundary:open", "boundary:closed",
            "permission:allow", "permission:deny", "same-concept:uses",
            "same-concept:ignores", "presence:required", "presence:optional",
        }));
    }
}
