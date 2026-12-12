namespace Umpire.Cli;

using Umpire.Architecture;
using Umpire.Vsa.Definition;
using MessagesParts = Umpire.Kernels.MessagesParts;

public sealed class ToolDefinition : VsaDefinition {
    protected override void Rules(RuleBook rules) {
        rules.For<Domain>().And<Requests.Handlers>()
            .Uses<FilesLibraries>().And<VersionLibraries>().And<ConfigLibraries>();
        rules.For<Host>().Uses<Requests.Contracts>().And<Domain.Shared>().Under<Plugin>();
        rules.For<Host>().Uses<MessagesParts.Contracts>();
    }
}
