namespace Umpire.Vsa.Commands;

using Umpire.Markers;
using Umpire.Messages.Contracts;
using Umpire.Vsa.Commands;

[AutoRegister]
public abstract class CommandHandler<TCommand, TResult> : IHandler<TCommand, TResult>
    where TCommand : class, ICommand<TResult> {
    public abstract Task<Result<TResult>> HandleAsync(IEnvelope<TCommand> envelope);
}
