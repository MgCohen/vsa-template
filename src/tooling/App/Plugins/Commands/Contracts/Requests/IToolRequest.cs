namespace Umpire.Cli.Plugins.Commands.Contracts.Requests;

using Umpire.Cli.Plugins.Commands.Domain.Shared;
using Umpire.Vsa.Contracts.Requests;

public interface IToolRequest<TSelf, TResponse> : IRequest<TResponse>
    where TSelf : IToolRequest<TSelf, TResponse>
    where TResponse : IResponse {
    static abstract CommandForm Form { get; }

    static abstract TSelf From(ToolCall call);
}
