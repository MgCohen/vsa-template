namespace Composition.Tests.Pipeline;

using Umpire.Messages.Handlers;
using Umpire.Vsa.Handlers.Commands;
using Umpire.Vsa.Handlers.Events;
using Umpire.Vsa.Handlers.Requests;

public static class TestPipelineBuilderExtensions {
    public static PipelineBuilder CallsTestHandlers(this PipelineBuilder builder) =>
        builder
            .Calls(typeof(TestHandlerCall<>))
            .CallsCommandHandlers()
            .CallsRequestHandlers()
            .CallsEventHandlers();
}
