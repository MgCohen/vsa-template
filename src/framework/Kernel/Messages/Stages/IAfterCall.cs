namespace Umpire.Messages.Handlers;

using Umpire.Messages.Contracts;

public interface IAfterCall : IBehaviour {
    Task CallAsync(Envelope envelope);
}
