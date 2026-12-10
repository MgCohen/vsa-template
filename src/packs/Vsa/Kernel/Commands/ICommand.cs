namespace Umpire.Vsa.Commands;

using Umpire.Messages.Contracts;

public interface ICommand<TResult> : IMessage<TResult>;
