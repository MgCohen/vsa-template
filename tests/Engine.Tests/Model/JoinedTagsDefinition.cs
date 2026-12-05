namespace CheckModel.Tests;

using Umpire.Architecture;
using Definition = Umpire.Architecture.Definition;

public sealed class JoinedTagsDefinition : Definition {
    protected override void Define(Part root, Part kernel) {
        root.Add<Source>();
        root.Add<Goal>();
    }

    protected override void Rules(RuleBook rules) {
        rules.For<Source>().Uses<Goal>(Access.Internal & Depth.Self);
        rules.For<Source>().Uses<Goal>(Access.Internal & Access.Public);
    }

    public sealed record Source : Concept;

    public sealed record Goal : Concept;
}
