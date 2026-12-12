namespace Bus.Tests.Registration.G6Validator {
    using Umpire.Kernels;
    using Umpire.Messages.Contracts;
    using Umpire.Messages.Handlers;

    public sealed class G6ValidatorModule : Module;

    public sealed record Coined : IMessage;

    public sealed class CoinedReaction : Reaction<Coined> {
        public override Task<Result> HandleAsync(IEnvelope<Coined> envelope) => Task.FromResult(Result.Success);
    }

    public sealed class CoinedCheck : Validator<Coined> {
        public override Error? Validate(IEnvelope<Coined> envelope) => null;
    }
}

namespace Bus.Tests.Registration.G6Derived {
    using Umpire.Kernels;
    using Umpire.Messages.Contracts;
    using Umpire.Messages.Handlers;

    public sealed class G6DerivedModule : Module;

    public abstract class GateValidator<TMessage> : Validator<TMessage> where TMessage : class;

    public interface IPassing : IMessage;

    public sealed record Passed : IPassing;

    public sealed class PassedReaction(Lines lines) : Reaction<Passed> {
        public override Task<Result> HandleAsync(IEnvelope<Passed> envelope) {
            lines.Add(nameof(PassedReaction));
            return Task.FromResult(Result.Success);
        }
    }

    public sealed class PassedCheck(Lines lines) : GateValidator<Passed> {
        public override Error? Validate(IEnvelope<Passed> envelope) {
            lines.Add(nameof(PassedCheck));
            return null;
        }
    }
}

namespace Bus.Tests.Registration.G6Dual {
    using Umpire.Kernels;
    using Umpire.Messages.Contracts;
    using Umpire.Messages.Handlers;

    public sealed class G6DualModule : Module;

    public interface IDualMark;

    public interface IDual : IMessage;

    public sealed record Dual : IDual;

    public sealed class DualHook(Lines lines) : AfterHook<IDual>, IBeforeCall {
        public Task<object> CallAsync(Envelope envelope) {
            lines.Add("DualHook before");
            return Task.FromResult(envelope.Message);
        }

        public override Task AfterAsync(IEnvelope<IDual> envelope, IMessageResult outcome) {
            lines.Add("DualHook after");
            return Task.CompletedTask;
        }
    }

    public sealed class DualReaction(Lines lines) : Reaction<Dual> {
        public override Task<Result> HandleAsync(IEnvelope<Dual> envelope) {
            lines.Add(nameof(DualReaction));
            return Task.FromResult(Result.Success);
        }
    }
}

namespace Bus.Tests.Registration.G6Empty {
    using Umpire.Kernels;

    public sealed class G6EmptyModule : Module;
}

namespace Bus.Tests.OrphanUnseen {
    using Umpire.Messages.Contracts;

    public sealed record Taxed : ICommand<int>;

    public sealed record Loaned : IMessage<int>;

    public sealed class TaxedReaction(Lines lines) : Reaction<Taxed> {
        public override Task<Result> HandleAsync(IEnvelope<Taxed> envelope) {
            lines.Add(nameof(TaxedReaction));
            return Task.FromResult(Result.Success);
        }
    }

    public sealed class LoanedReaction(Lines lines) : Reaction<Loaned> {
        public override Task<Result> HandleAsync(IEnvelope<Loaned> envelope) {
            lines.Add(nameof(LoanedReaction));
            return Task.FromResult(Result.Success);
        }
    }

    public sealed class LoanedResponder(Lines lines) : Responder<Loaned, int> {
        public override Task<Result<int>> HandleAsync(IEnvelope<Loaned> envelope) {
            lines.Add(nameof(LoanedResponder));
            return Task.FromResult<Result<int>>(1);
        }
    }
}
