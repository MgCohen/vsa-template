namespace Umpire.Messages.Handlers;

using Umpire.Messages.Contracts;

public interface IBeforeCall : IBehaviour {
    Task<object> CallAsync(Envelope envelope);
}
