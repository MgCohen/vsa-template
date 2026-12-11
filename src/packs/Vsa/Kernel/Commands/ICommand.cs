namespace Umpire.Vsa.Commands;

using Umpire.Messages.Contracts;

public interface ICommand;

public interface ICommand<TResult> : ICommand, IMessage<TResult>;
