namespace Umpire.Kernels;

using Umpire.Messages.Contracts;

public interface IOperationConverter {
    IReadOnlyCollection<string> Names { get; }

    bool Accepts(Type message);

    Type? MessageOf(string name);

    Result<object> Convert(Operation operation);
}
