namespace Umpire.Vsa.Definition;

using Umpire.Architecture;
using Umpire.Messages.Contracts;
using Umpire.Vsa.Requests;

public record Requests : Layer {
    protected override void Configure(PartOptions defaults) {
        defaults.Depth = Depth.Self;
    }

    public record Contracts : Contract {
        public override IReadOnlyList<Type> OfTypes => [typeof(IRequest<>), typeof(IResponse)];
    }

    public record Handlers : Handler {
        public override IReadOnlyList<Type> OfTypes => [typeof(RequestHandler<,>)];
    }
}
