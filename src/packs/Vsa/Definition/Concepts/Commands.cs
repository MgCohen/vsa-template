namespace Umpire.Vsa.Definition;

using Umpire.Architecture;
using Umpire.Messages.Handlers;
using Umpire.Vsa.Commands;

public record Commands : Layer {
    protected override void Configure(PartOptions defaults) {
        defaults.Depth = Depth.Self;
    }

    public record Contracts : Contract {
        public override IReadOnlyList<Type> OfTypes => [typeof(ICommand<>)];
    }

    public record Handlers : Handler {
        public override IReadOnlyList<Type> OfTypes => [typeof(CommandHandler<,>)];
    }

    public record Hooks : Hook {
        public override IReadOnlyList<Type> OfTypes => [typeof(BeforeHook<>), typeof(AfterHook<>)];
    }
}
