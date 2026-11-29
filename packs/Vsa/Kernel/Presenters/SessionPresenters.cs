namespace Umpire.Vsa.Presenters;

using Umpire.Messages.Handlers;

public sealed class SessionPresenters(Session session) : IHandlerSource {
    public object? Find(Type handler) => session.IsOpen ? session.Find(handler) : null;
}
