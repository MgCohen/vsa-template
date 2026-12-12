namespace Composition.Fixtures.S5;

using Composition.Tests.Pipeline;
using Umpire.Kernels;
using Umpire.Messages.Contracts;

public sealed class S5Module : Module;

public interface ILeftOrder : IMessage<int>;

public interface IRightOrder : IMessage<int>;

public sealed record TiedOrder : ILeftOrder, IRightOrder;

public sealed class LeftOrderResponder : ITestHandler<ILeftOrder, int> {
    public Task<Result<int>> HandleAsync(IEnvelope<ILeftOrder> envelope) => Task.FromResult<Result<int>>(1);
}

public sealed class RightOrderResponder : ITestHandler<IRightOrder, int> {
    public Task<Result<int>> HandleAsync(IEnvelope<IRightOrder> envelope) => Task.FromResult<Result<int>>(2);
}
