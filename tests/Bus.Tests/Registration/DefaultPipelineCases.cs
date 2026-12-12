namespace Bus.Tests.Registration.G5Hooks {
    using Umpire.Kernels;
    using Umpire.Messages.Contracts;
    using Umpire.Messages.Handlers;

    public sealed class G5HooksModule : Module;

    public sealed record Hooked : IMessage;

    public sealed class HookedReaction(Lines lines) : Reaction<Hooked> {
        public override Task<Result> HandleAsync(IEnvelope<Hooked> envelope) {
            lines.Add(nameof(HookedReaction));
            return Task.FromResult(Result.Success);
        }
    }

    public sealed class HookedCheck(Lines lines) : Validator<Hooked> {
        public override Error? Validate(IEnvelope<Hooked> envelope) {
            lines.Add(nameof(HookedCheck));
            return null;
        }
    }

    public sealed class HookedBeforeHook(Lines lines) : BeforeHook<Hooked> {
        public override Task<Hooked> BeforeAsync(IEnvelope<Hooked> envelope) {
            lines.Add(nameof(HookedBeforeHook));
            return Task.FromResult(envelope.Message);
        }
    }

    public sealed class HookedAfterHook(Lines lines) : AfterHook<Hooked> {
        public override Task AfterAsync(IEnvelope<Hooked> envelope, IMessageResult outcome) {
            lines.Add(nameof(HookedAfterHook));
            return Task.CompletedTask;
        }
    }
}

namespace Bus.Tests.Registration.G5Own {
    using Umpire.Kernels;
    using Umpire.Messages.Contracts;

    public sealed class G5OwnModule : Module;

    public sealed record Owned : IMessage;

    public sealed record Lone : IMessage;

    public sealed class OwnedReaction(Lines lines) : Reaction<Owned> {
        public override Task<Result> HandleAsync(IEnvelope<Owned> envelope) {
            lines.Add(nameof(OwnedReaction));
            return Task.FromResult(Result.Success);
        }
    }

    public sealed class DefaultOwnedReaction(Lines lines) : Reaction<Owned> {
        public override Task<Result> HandleAsync(IEnvelope<Owned> envelope) {
            lines.Add(nameof(DefaultOwnedReaction));
            return Task.FromResult(Result.Success);
        }
    }

    public sealed class LoneReaction(Lines lines) : Reaction<Lone> {
        public override Task<Result> HandleAsync(IEnvelope<Lone> envelope) {
            lines.Add(nameof(LoneReaction));
            return Task.FromResult(Result.Success);
        }
    }
}

namespace Bus.Tests.Registration.G5Without {
    using Umpire.Kernels;
    using Umpire.Messages.Contracts;

    public sealed class G5WithoutModule : Module;

    public sealed record Piped : IMessage;

    public sealed class PipedReaction(Lines lines) : Reaction<Piped> {
        public override Task<Result> HandleAsync(IEnvelope<Piped> envelope) {
            lines.Add(nameof(PipedReaction));
            return Task.FromResult(Result.Success);
        }
    }
}

namespace Bus.Tests.G5Unseen {
    using Umpire.Messages.Contracts;

    public sealed record Unpiped : IMessage;

    public sealed class UnpipedReaction(Lines lines) : Reaction<Unpiped> {
        public override Task<Result> HandleAsync(IEnvelope<Unpiped> envelope) {
            lines.Add(nameof(UnpipedReaction));
            return Task.FromResult(Result.Success);
        }
    }
}

namespace Bus.Tests.Registration.G6Handler {
    using Umpire.Kernels;
    using Umpire.Messages.Contracts;

    public sealed class G6HandlerModule : Module;

    public sealed record Stray : IMessage;

    public sealed class StrayReaction : Reaction<Stray> {
        public override Task<Result> HandleAsync(IEnvelope<Stray> envelope) => Task.FromResult(Result.Success);
    }
}

namespace Bus.Tests.Registration.G6Hook {
    using Umpire.Kernels;
    using Umpire.Messages.Contracts;
    using Umpire.Messages.Handlers;

    public sealed class G6HookModule : Module;

    public sealed record Watched : IMessage;

    public sealed class WatchedReaction : Reaction<Watched> {
        public override Task<Result> HandleAsync(IEnvelope<Watched> envelope) => Task.FromResult(Result.Success);
    }

    public sealed class WatchedAfterHook : AfterHook<Watched> {
        public override Task AfterAsync(IEnvelope<Watched> envelope, IMessageResult outcome) => Task.CompletedTask;
    }
}
