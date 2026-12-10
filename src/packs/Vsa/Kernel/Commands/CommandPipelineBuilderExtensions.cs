namespace Umpire.Vsa.Commands;

using Umpire.Messages.Handlers;

public static class CommandPipelineBuilderExtensions {
    public static PipelineBuilder CallsCommandHandlers(this PipelineBuilder builder) =>
        builder.Calls(typeof(CommandHandlerCall<,>));
}
