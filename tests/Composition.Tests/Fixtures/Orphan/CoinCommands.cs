namespace Composition.Fixtures.Orphan;

using Composition.Tests.Pipeline;
using Umpire.Messages.Contracts;

public sealed record CoinTax : ICommand<int>;

public sealed class CoinTaxSeen : ITestReaction<CoinTax> {
    public Task<Result> HandleAsync(IEnvelope<CoinTax> envelope) => Task.FromResult(Result.Success);
}

public sealed record CoinLoan : ICommand<int>;

public sealed class CoinLoanSeen : ITestReaction<CoinLoan> {
    public Task<Result> HandleAsync(IEnvelope<CoinLoan> envelope) => Task.FromResult(Result.Success);
}

public sealed class CoinLoanResponder : ITestHandler<CoinLoan, int> {
    public Task<Result<int>> HandleAsync(IEnvelope<CoinLoan> envelope) => Task.FromResult<Result<int>>(1);
}
