namespace Umpire.Vsa.Definition;

using Umpire.Architecture;
using Umpire.Kernels.Blocks;

public record Plugin : Module {
    public override string Folder => "Plugins";

    protected override void Define(Part part) {
        part.Add<Domain>().Add<Domain.Shared>();
        part.Add<Infrastructure>().And<Presenters>();
        part.Add<Requests>().Add<Requests.Contracts>().And<Requests.Handlers>().InParentFolder();
        part.Add<Events>().Add<Events.Contracts>().And<Events.Handlers>().And<Events.Hooks>().InParentFolder();
        part.Add<Commands>().Add<Commands.Contracts>().And<Commands.Handlers>().And<Commands.Hooks>().InParentFolder();
    }
}
