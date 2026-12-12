namespace Umpire.Vsa.Definition;

using Umpire.Messages.Handlers;

public record Hooks : Hook {
    public override IReadOnlyList<Type> OfTypes => [typeof(BeforeHook<>), typeof(AfterHook<>)];
}
