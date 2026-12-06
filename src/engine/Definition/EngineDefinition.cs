namespace UmpireEngine;

using Umpire.Architecture;
using Umpire.Architecture.Blocks;
using Umpire.Vsa.Definition;
using DefinitionRoot = Umpire.Architecture.Blocks.Definition;
using Core = Umpire.Kernels.Blocks.Core;
using KernelParts = Umpire.Kernels.KernelParts;
using MessagesParts = Umpire.Kernels.MessagesParts;
using Module = Umpire.Kernels.Blocks.Module;

public sealed class EngineDefinition : VsaDefinition {
    protected override void Configure(DefinitionConfig config) => config.Roots.Add<Entries>();

    protected override void Rules(RuleBook rules) {
        rules.For<Contracts.Commands>().And<Handlers.Commands>().And<Infrastructure>().And<Domain.Shared>()
            .Uses<EngineLibraries>().And<VersionLibraries>().And<ConfigLibraries>();
        rules.For<Infrastructure>().Uses<KernelParts.Utility>().And<KernelParts.Paths>();
        rules.For<Domain>().Uses<KernelParts.Paths>().And<EngineLibraries>();
        rules.For<Domain>().And<Domain.Shared>().Uses<Domain>().Under<Kernel>();
        rules.For<Plugin>(Depth.Self).Uses<EngineLibraries>();
        rules.For<Host>().And<App>(Depth.Self).Uses<EngineLibraries>().And<VersionLibraries>();
        rules.For<Host>().Uses<Contracts.Requests>().And<Domain.Shared>().And<Infrastructure>().Under<Plugin>();
        rules.For<DefinitionRoot>().Uses<EngineLibraries>();
        rules.For<Entries>().Uses<App>(Depth.Self).And<Core>().And<UmpireLibraries>()
            .And<EngineLibraries>().And<VersionLibraries>().And<ConfigLibraries>();
        rules.For<Entries>().Uses<Domain.Shared>().And<Infrastructure>().Under<Plugin>();
        rules.For<Entries>().Uses<Module>(Depth.Self).And<Contracts.Requests>().And<Composition>().And<MessagesParts.Contracts>();
    }
}
