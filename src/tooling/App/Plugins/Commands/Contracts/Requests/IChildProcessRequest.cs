namespace Umpire.Cli.Plugins.Commands.Contracts.Requests;

using Umpire.Messages.Contracts;

public interface IChildProcessRequest<TResponse> : IRequest<TResponse> where TResponse : IResponse;
