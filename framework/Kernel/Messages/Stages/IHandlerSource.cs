namespace Umpire.Messages.Handlers;

public interface IHandlerSource {
    object? Find(Type handler);
}
