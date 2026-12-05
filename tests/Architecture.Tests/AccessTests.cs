namespace EngineCore.Tests;

using Facts.Infrastructure;
using Model.Infrastructure;
using Umpire.Architecture;

public record OpenTarget : Concept;

public record ClosedTarget : Concept {
    protected override void Configure(PartOptions defaults) {
        defaults.Access = Access.Internal;
    }
}

public class VisibilityShapes {
    public int PublicMember() => PrivateProtectedMember() + PrivateMember();

    protected internal int ProtectedInternalMember() => 0;

    protected int ProtectedMember() => 0;

    internal int InternalMember() => 0;

    private protected int PrivateProtectedMember() => 0;

    int PrivateMember() => 0;

    internal static Umpire.CheckModel.TypeFacts Type() {
        var dll = typeof(VisibilityShapes).Assembly.Location;
        var facts = new DllSource().Read(new DllQuery([dll], []));
        return DllProjectFacts.Of(facts, Path.GetDirectoryName(dll)!).Single().Files.SelectMany(f => f.Types)
            .Single(t => t.Name.FullName == typeof(VisibilityShapes).FullName);
    }
}

public sealed class AccessDefinition<TTarget>(Access options, Access? method) : Definition where TTarget : Concept, new() {
    public Access UserAccess => new ResolvedDefinition(this).UseRules.Single(p => p.From.Is(typeof(User)) && p.To.Is(typeof(TTarget))).Access;

    protected override void Configure(DefinitionConfig config) {
        config.Defaults.Access = options;
    }

    protected override void Define(Part block, Part kernel) {
        block.Add<User>();
        block.Add<TTarget>();
    }

    protected override void Rules(RuleBook rules) {
        rules.For<User>().Uses<TTarget>(method);
    }
}

public sealed class AccessTests {
    [TestCase("Internal", "Public", ExpectedResult = true)]
    [TestCase("Internal", "Internal", ExpectedResult = true)]
    [TestCase("Public", "Public", ExpectedResult = true)]
    [TestCase("Public", "Internal", ExpectedResult = false)]
    public bool An_access_is_within_a_limit_that_is_the_same_or_wider(string access, string limit) {
        return TagName.Of<Access>(access).IsWithin(TagName.Of<Access>(limit));
    }

    [TestCase("Public", "Internal", ExpectedResult = "Internal")]
    [TestCase("Internal", "Public", ExpectedResult = "Internal")]
    [TestCase("Public", "Public", ExpectedResult = "Public")]
    public string The_narrowest_access_is_the_smaller_value(string first, string second) {
        return TagName.Of<Access>(first).Narrowest(TagName.Of<Access>(second)).ToString();
    }

    [TestCase("PublicMember", ExpectedResult = "Public")]
    [TestCase("ProtectedInternalMember", ExpectedResult = "Public")]
    [TestCase("ProtectedMember", ExpectedResult = "Public")]
    [TestCase("InternalMember", ExpectedResult = "Internal")]
    [TestCase("PrivateProtectedMember", ExpectedResult = "Internal")]
    [TestCase("PrivateMember", ExpectedResult = "Internal")]
    public string A_member_visibility_maps_to_internal_or_public(string member) {
        var access = Umpire.CheckModel.Exposure.AccessOf(VisibilityShapes.Type().Content.Members.First(m => m.Name == member).Access);
        return access.ToString();
    }

    [Test]
    public void With_no_other_access_the_options_decide() {
        Assert.That(new AccessDefinition<OpenTarget>(Access.Internal, null).UserAccess, Is.EqualTo(Access.Internal));
    }

    [Test]
    public void With_no_options_set_the_access_is_public() {
        Assert.That(PartOptions.BuiltIn.Access, Is.EqualTo(Access.Public));
    }

    [Test]
    public void The_layer_body_wins_over_the_options() {
        Assert.That(new AccessDefinition<ClosedTarget>(Access.Public, null).UserAccess, Is.EqualTo(Access.Internal));
    }

    [Test]
    public void The_method_parameter_wins_over_the_layer_body() {
        Assert.That(new AccessDefinition<ClosedTarget>(Access.Internal, Access.Public).UserAccess, Is.EqualTo(Access.Public));
    }
}
