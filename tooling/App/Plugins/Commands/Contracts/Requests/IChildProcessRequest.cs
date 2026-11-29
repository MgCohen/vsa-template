namespace Umpire.Cli.Plugins.Commands.Contracts.Requests;

using Umpire.Vsa.Contracts.Requests;

public interface IChildProcessRequest<TResponse> : IRequest<TResponse> where TResponse : IResponse;
