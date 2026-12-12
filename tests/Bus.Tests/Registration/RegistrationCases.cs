namespace Bus.Tests.Registration.G1 {
    using Umpire.Kernels;
    using Umpire.Messages.Contracts;

    public sealed class G1Module : Module;

    public sealed record Sorted : IMessage;

    public interface IRouted : IMessage;

    public interface IReplayable;

    public sealed record Kept : IRouted, IReplayable;

    public sealed record Skipped : IRouted;

    public sealed class PlainReaction(Lines lines) : Reaction<Sorted> {
        public override Task<Result> HandleAsync(IEnvelope<Sorted> envelope) {
            lines.Add(nameof(PlainReaction));
            return Task.FromResult(Result.Success);
        }
    }

    public sealed class SpecialReaction(Lines lines) : Reaction<Sorted> {
        public override Task<Result> HandleAsync(IEnvelope<Sorted> envelope) {
            lines.Add(nameof(SpecialReaction));
            return Task.FromResult(Result.Success);
        }
    }

    public sealed class RoutedReaction(Lines lines) : Reaction<IRouted> {
        public override Task<Result> HandleAsync(IEnvelope<IRouted> envelope) {
            lines.Add($"{nameof(RoutedReaction)} {envelope.Message.GetType().Name}");
            return Task.FromResult(Result.Success);
        }
    }
}

namespace Bus.Tests.Registration.G2 {
    using Umpire.Kernels;
    using Umpire.Messages.Contracts;
    using Umpire.Messages.Handlers;

    public sealed class G2Module : Module;

    public sealed record Checked : IMessage;

    public sealed class FailingCheck : Validator<Checked> {
        public override Error? Validate(IEnvelope<Checked> envelope) => new("checked.failed", "The check fails.");
    }

    public sealed class CheckedReaction(Lines lines) : Reaction<Checked> {
        public override Task<Result> HandleAsync(IEnvelope<Checked> envelope) {
            lines.Add(nameof(CheckedReaction));
            return Task.FromResult(Result.Success);
        }
    }
}

namespace Bus.Tests.Registration.G2Hooks {
    using Umpire.Kernels;
    using Umpire.Messages.Contracts;
    using Umpire.Messages.Handlers;

    public sealed class G2HooksModule : Module;

    public sealed record Noticed : IMessage;

    public sealed class NoticedReaction(Lines lines) : Reaction<Noticed> {
        public override Task<Result> HandleAsync(IEnvelope<Noticed> envelope) {
            lines.Add(nameof(NoticedReaction));
            return Task.FromResult(Result.Success);
        }
    }

    public sealed class NoticedBeforeHook(Lines lines) : BeforeHook<Noticed> {
        public override Task<Noticed> BeforeAsync(IEnvelope<Noticed> envelope) {
            lines.Add(nameof(NoticedBeforeHook));
            return Task.FromResult(envelope.Message);
        }
    }

    public sealed class NoticedAfterHook(Lines lines) : AfterHook<Noticed> {
        public override Task AfterAsync(IEnvelope<Noticed> envelope, IMessageResult outcome) {
            lines.Add(nameof(NoticedAfterHook));
            return Task.CompletedTask;
        }
    }
}

namespace Bus.Tests.Registration.G3 {
    using Umpire.Kernels;
    using Umpire.Messages.Contracts;

    public sealed class G3Module : Module;

    public record Moved : IMessage;

    public sealed record Jumped : Moved;

    public interface IMarked : IMessage;

    public record Plain : IMessage;

    public sealed record Dual : Plain, IMarked;

    public sealed class JumpedReaction(Lines lines) : Reaction<Jumped> {
        public override Task<Result> HandleAsync(IEnvelope<Jumped> envelope) {
            lines.Add(nameof(JumpedReaction));
            return Task.FromResult(Result.Success);
        }
    }

    public sealed class DualReaction(Lines lines) : Reaction<Dual> {
        public override Task<Result> HandleAsync(IEnvelope<Dual> envelope) {
            lines.Add(nameof(DualReaction));
            return Task.FromResult(Result.Success);
        }
    }
}

namespace Bus.Tests.Registration.G3Tie {
    using Umpire.Kernels;
    using Umpire.Messages.Contracts;

    public sealed class G3TieModule : Module;

    public interface ILeft : IMessage;

    public interface IRight : IMessage;

    public sealed record Split : ILeft, IRight;

    public sealed class SplitReaction : Reaction<Split> {
        public override Task<Result> HandleAsync(IEnvelope<Split> envelope) => Task.FromResult(Result.Success);
    }
}

namespace Bus.Tests.Registration.G3ClassWins {
    using Umpire.Kernels;
    using Umpire.Messages.Contracts;

    public sealed class G3ClassWinsModule : Module;

    public record First : IMessage;

    public record Second : First;

    public interface IShortcut : IMessage;

    public sealed record Third : Second, IShortcut;

    public sealed class ThirdReaction(Lines lines) : Reaction<Third> {
        public override Task<Result> HandleAsync(IEnvelope<Third> envelope) {
            lines.Add(nameof(ThirdReaction));
            return Task.FromResult(Result.Success);
        }
    }
}

namespace Bus.Tests.Registration.G3Distance {
    using Umpire.Kernels;
    using Umpire.Messages.Contracts;

    public sealed class G3DistanceModule : Module;

    public interface IFar : IMessage;

    public interface IMiddle : IFar;

    public interface INear : IMessage;

    public sealed record Spread : IMiddle, INear;

    public sealed class SpreadReaction : Reaction<Spread> {
        public override Task<Result> HandleAsync(IEnvelope<Spread> envelope) => Task.FromResult(Result.Success);
    }
}

namespace Bus.Tests.Registration.G5 {
    using Umpire.Kernels;
    using Umpire.Messages.Contracts;

    public sealed class G5Module : Module;

    public sealed record Ticked : IMessage;

    public sealed class TickedReaction(Lines lines) : Reaction<Ticked> {
        public override Task<Result> HandleAsync(IEnvelope<Ticked> envelope) {
            lines.Add(nameof(TickedReaction));
            return Task.FromResult(Result.Success);
        }
    }
}
