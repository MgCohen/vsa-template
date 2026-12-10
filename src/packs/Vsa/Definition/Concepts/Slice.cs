namespace Umpire.Vsa.Definition;

using Umpire.Architecture;
using Umpire.Architecture.Blocks;
using Umpire.Messages.Handlers;
using KernelParts = Umpire.Kernels.KernelParts;
using MessagesParts = Umpire.Kernels.MessagesParts;

public record Slice : Block {
    public override string Folder => "Slices";

    protected override void Define(Part part) {
        part.Add<Requests.Contracts>().And<Events.Contracts>().And<Commands.Contracts>()
            .And<Requests.Handlers>().And<Events.Handlers>().And<Commands.Handlers>()
            .And<Events.Hooks>().And<Commands.Hooks>()
            .And<Validators>()
            .InParentFolder();
        part.Add<Requests.Handlers>().Takes<Requests.Contracts>().InSame<Slice>();
        part.Add<Commands.Handlers>().Takes<Commands.Contracts>().InSame<Slice>();
    }

    protected override void Rules(RuleBook rules) {
        rules.For<Slice>().Has<Handler>(Depth.Self).AtLeast(1);
        rules.For<Slice>().Has<Handler>(Depth.Self).OfOneKind();
        rules.For<Requests.Contracts>().Has<Requests.Handlers>(Depth.Self).Exactly(1);
        rules.For<Commands.Contracts>().Has<Commands.Handlers>(Depth.Self).Exactly(1);
        rules.For<Validators>().Uses<Handler>().And<Contract>().And<KernelParts.Messages>().And<MessagesParts.Contracts>()
            .And<Shared>()
            .And<Domain>(Access.Internal).And<Domain.Shared>();
        rules.For<Validators>().Uses<Contract>().InSame<Slice>();
        rules.For<Validators>().Uses<Requests>().And<Events>().And<Commands>().Under<Kernel>();
        rules.For<Validators>().Uses<Contract>().And<Handler>().Under<Plugin>();
    }

    public record Shared : Layer {
        public override string Folder => "Slices/Shared";
    }

    public record Validators : Layer {
        public override IReadOnlyList<Type> OfTypes => [typeof(Validator<>)];
    }
}
