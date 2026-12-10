namespace Umpire.Vsa.Definition;

using Umpire.Architecture;
using Umpire.Architecture.Blocks;
using Umpire.Architecture.Traits;
using Umpire.Kernels.Blocks;
using Core = Umpire.Kernels.Blocks.Core;
using DefinitionRoot = Umpire.Architecture.Blocks.Definition;
using MessagesComponent = Umpire.Kernels.MessagesComponent;
using KernelParts = Umpire.Kernels.KernelParts;
using MessagesParts = Umpire.Kernels.MessagesParts;

public class VsaDefinition<TKernel> : Umpire.Kernels.Definition<TKernel> where TKernel : VsaKernel {
    protected override void Configure(DefinitionConfig config) {
        config.Defaults.SameConcept = SameConcept.Uses;
        config.Defaults.Boundary = Boundary.Closed;
        config.Roots.Add<App>("App");
        config.Roots.Add<Views>();
    }

    protected override void Define(Part root, Part kernel) {
        kernel.Add<Domain>().And<Infrastructure>().And<Presenters>();
        kernel.Add<Requests>().And<Events>().And<Commands>();
        kernel.Add<Views>();
        root.AddBlock<MessagesComponent>();
        root.Add<Host>();
        root.AddBlockGroup<Pack>("Packs");
        root.AddGroup<Plugin>(Boundary.Open);
        root.AddGroup<Feature>();
    }

    protected override void Rules(RuleBook rules) {
        rules.For<Kernel>().Uses<Kernel>();
        rules.For<Domain>().Uses<Domain.Shared>();
        rules.For<Infrastructure>().Uses<Domain>();
        rules.For<Infrastructure>().Uses<Requests>().And<Events>().And<Commands>()
            .And<KernelParts.Messages>().And<MessagesParts.Contracts>();
        rules.For<Contract>().Uses<MessagesParts.Contracts>();
        rules.For<Requests>().And<Events>().And<Commands>().Under<Kernel>().Uses<MessagesParts.Contracts>();
        rules.For<Handler>().Uses<KernelParts.Messages>();
        rules.For<Presenters>().Uses<Contract>().And<MessagesParts.Contracts>()
            .And<Requests.Contracts>(Access.Internal).And<Events.Contracts>(Access.Internal).And<Domain.Shared>(Access.Internal)
            .And<Slice.Shared>(Access.Internal);
        rules.For<Presenters>().Uses<Requests>().And<Events>().Under<Kernel>();
        rules.For<Contract>().Uses<Contract>().And<MessagesParts.Contracts>().And<Domain.Shared>().And<Slice.Shared>();
        rules.For<Slice.Shared>().Uses<MessagesParts.Contracts>().And<Domain.Shared>().And<Slice.Shared>();
        rules.For<Contract>().And<Slice.Shared>().Uses<Requests>().And<Events>().And<Commands>().Under<Kernel>();
        rules.For<Slice.Shared>().Uses<Contract>().Under<Plugin>();
        rules.For<Handler>()
            .Uses<Handler>().And<Contract>().And<KernelParts.Messages>().And<MessagesParts.Contracts>()
            .And<Slice.Shared>()
            .And<Domain>(Access.Internal).And<Infrastructure>(Access.Internal);
        rules.For<Handler>().Uses<Requests>().And<Events>().And<Commands>().Under<Kernel>();
        rules.For<Requests.Handlers>().Uses<Requests.Contracts>();
        rules.For<Events.Hooks>().Uses<Events.Handlers>();
        rules.For<Commands.Hooks>().Uses<Commands.Handlers>();

        rules.For<Plugin>().Denies<Feature>();
        rules.For<Domain>().Under<Plugin>().Denies<Domain>(Depth.Self).InOther<Plugin>();

        rules.For<Feature>().Uses<Domain.Shared>().InOther<Feature>();
        rules.For<Presenters>().And<Feature>(Depth.Self).Under<Feature>().Uses<Domain.Shared>(Access.Internal).InOther<Feature>();
        rules.For<Handler>().Under<Feature>()
            .Uses<Commands.Contracts>(Boundary.Open).And<Events.Contracts>(Boundary.Open);

        rules.For<Module>(Depth.Self).Uses<Kernel>().And<MessagesComponent>().And<KernelParts.Messages>().And<UmpireLibraries>().And<Plugin>(Access.Internal);
        rules.For<Module>(Depth.Self).Denies<Plugin>(Depth.Self);
        rules.For<Feature>(Depth.Self).Uses<Feature>(Access.Internal);
        rules.For<Module>(Depth.Self).Uses<Module.Settings>(Access.Public).InSame<Module>();
        rules.For<Module.Settings>().Uses<Kernel>().And<MessagesComponent>().And<KernelParts.Messages>().And<UmpireLibraries>();
        rules.For<Module.Settings>().Uses<Module>(Access.Internal).InSame<Module>();
        rules.For<Host>().Uses<Kernel>(Depth.Self).And<Core>().And<UmpireLibraries>();
        rules.For<Views>().Uses<Presenters>();
        rules.For<Views>().Uses<Hosts>().Under<Kernel>();
        rules.For<Views>().Uses<UmpireLibraries>();
        rules.For<Host>().Uses<Pack>();
        rules.For<App>(Depth.Self).Uses<Host>().And<DefinitionRoot>().And<Kernel>(Depth.Self).And<Core>().And<UmpireLibraries>()
            .And<Pack>();
        rules.For<DefinitionRoot>().Uses<Core>().And<UmpireLibraries>();
        rules.For<Host>().Uses<DefinitionRoot>();
        rules.For<Host>().Uses<Module>(Depth.Self);
        rules.For<Feature>().And<Plugin>().Uses<Pack>();

        KernelRules(rules);
        BusRules(rules);

        rules.For<Events.Handlers>().Denies<Requests.Contracts>();
        rules.For<Requests.Contracts>().Under<Feature>().Are(Trait.Record | Trait.Abstract);
        rules.For<Domain.Shared>().Are<Immutable>();
    }

    static void KernelRules(RuleBook rules) {
        rules.For<Domain>().And<Infrastructure>().And<Presenters>().And<Views>()
            .And<Requests>().And<Events>().And<Commands>().Under<Kernel>()
            .Denies<Domain>().And<Infrastructure>().And<Presenters>().And<Views>()
            .And<Requests>().And<Events>().And<Commands>().Under<Kernel>();
        rules.For<Infrastructure>().Under<Kernel>().Uses<Domain>().Under<Kernel>();
        rules.For<Presenters>().And<Views>().Under<Kernel>().Uses<Requests>().And<Events>().Under<Kernel>();
        rules.For<Views>().Under<Kernel>().Uses<Presenters>().Under<Kernel>();
    }

    static void BusRules(RuleBook rules) {
        rules.For<App>(Depth.Self).And<Host>().And<DefinitionRoot>().And<Kernel>(Depth.Self).Denies<KernelParts.Messages>();
        rules.For<Domain>().And<Views>().Under<Kernel>().Denies<KernelParts.Messages>();
        rules.For<KernelParts.Messages>().Denies<Kernel>(Depth.Self);
        rules.For<KernelParts.Messages>()
            .Denies<Domain>().And<Infrastructure>().And<Presenters>().And<Views>()
            .And<Requests>().And<Events>().And<Commands>().Under<Kernel>();
    }
}
