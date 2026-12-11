namespace Umpire.Vsa.Definition;

using Umpire.Architecture;
using Umpire.Messages.Handlers;
using Umpire.Vsa.Events;

public record Events : Layer {
    protected override void Configure(PartOptions defaults) {
        defaults.Depth = Depth.Self;
    }

    public record Contracts : Contract {
        public override IReadOnlyList<Type> OfTypes => [typeof(IntegrationEvent)];
    }

    public record Handlers : Handler {
        public override IReadOnlyList<Type> OfTypes => [typeof(IntegrationEventHandler<>)];
    }

    public record Hooks : Hook {
        public override IReadOnlyList<Type> OfTypes => [typeof(BeforeHook<>), typeof(AfterHook<>)];
    }
}
