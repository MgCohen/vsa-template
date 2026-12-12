namespace Bus.Tests.Scopes.Order.Lyre {
    using Umpire.Kernels;
    using Umpire.Messages.Contracts;
    using Umpire.Messages.Handlers;

    public sealed class LyreModule : Module;

    public interface IWideMark;

    public interface ILyre : IMessage;

    public sealed record Lyre : ILyre;

    public sealed class LyreWide(Lines lines) : AfterHook<ILyre>, IWideMark {
        public override TriggerScope? Scope => TriggerScope.EachPublish;

        public override Task AfterAsync(IEnvelope<ILyre> envelope, IMessageResult outcome) {
            lines.Add("wide");
            return Task.CompletedTask;
        }
    }

    public sealed class LyreNear(Lines lines) : AfterHook<Lyre> {
        public override TriggerScope? Scope => TriggerScope.EachPublish;

        public override Task AfterAsync(IEnvelope<Lyre> envelope, IMessageResult outcome) {
            lines.Add("near");
            return Task.CompletedTask;
        }
    }

    public sealed class LyreB(Lines lines) : Reaction<ILyre> {
        public override Task<Result> HandleAsync(IEnvelope<ILyre> envelope) {
            lines.Add("b");
            return Task.FromResult(Result.Success);
        }
    }

    public sealed class LyreA(Lines lines) : Reaction<Lyre> {
        public override Task<Result> HandleAsync(IEnvelope<Lyre> envelope) {
            lines.Add("a");
            return Task.FromResult(Result.Success);
        }
    }
}

namespace Bus.Tests.Scopes.Order.Hum {
    using Umpire.Kernels;
    using Umpire.Messages.Contracts;
    using Umpire.Messages.Handlers;

    public sealed class HumModule : Module;

    public sealed record Hum : ICommand<int>;

    public sealed class HumPublish(Lines lines) : AfterHook<Hum, int> {
        public override TriggerScope? Scope => TriggerScope.EachPublish;

        public override Task AfterAsync(IEnvelope<Hum> envelope, Result<int> outcome) {
            lines.Add($"publish:{(outcome.IsSuccess ? "Success" : outcome.Error!.Code)}");
            return Task.CompletedTask;
        }
    }

    public sealed class HumPipe(Lines lines) : AfterHook<Hum, int> {
        public override TriggerScope? Scope => TriggerScope.EachPipeline;

        public override Task AfterAsync(IEnvelope<Hum> envelope, Result<int> outcome) {
            lines.Add($"pipe:{(outcome.IsSuccess ? "Success" : outcome.Error!.Code)}");
            return Task.CompletedTask;
        }
    }

    public sealed class HumTyped(Lines lines) : AfterHook<Hum, int> {
        public override Task AfterAsync(IEnvelope<Hum> envelope, Result<int> outcome) {
            lines.Add($"typed:{(outcome.IsSuccess ? "Success" : outcome.Error!.Code)}");
            return Task.CompletedTask;
        }
    }

    public sealed class HumOk(Lines lines) : Reaction<Hum> {
        public override Task<Result> HandleAsync(IEnvelope<Hum> envelope) {
            lines.Add("ok");
            return Task.FromResult(Result.Success);
        }
    }

    public sealed class HumResponder(Lines lines) : Responder<Hum, int> {
        public override int Priority => 1;

        public override Task<Result<int>> HandleAsync(IEnvelope<Hum> envelope) {
            lines.Add("responder");
            return Task.FromResult<Result<int>>(7);
        }
    }

    public sealed class HumFails(Lines lines) : Reaction<Hum> {
        public override int Priority => 2;

        public override Task<Result> HandleAsync(IEnvelope<Hum> envelope) {
            lines.Add("fail");
            return Task.FromResult<Result>(new Error("hum.fail", "hum failed"));
        }
    }
}

namespace Bus.Tests.Scopes.Order.Bow {
    using Umpire.Kernels;
    using Umpire.Messages.Contracts;
    using Umpire.Messages.Handlers;

    public sealed class BowModule : Module;

    public sealed record Bow : IMessage;

    public sealed class BowOk(Lines lines) : Reaction<Bow> {
        public override Task<Result> HandleAsync(IEnvelope<Bow> envelope) {
            lines.Add("ok");
            return Task.FromResult(Result.Success);
        }
    }

    public sealed class BowPipe(Lines lines) : BeforeHook<Bow> {
        public override TriggerScope? Scope => TriggerScope.EachPipeline;

        public override Task<Bow> BeforeAsync(IEnvelope<Bow> envelope) {
            lines.Add("pipe:0");
            return Task.FromResult(envelope.Message);
        }
    }

    public sealed class BowPublish(Lines lines) : BeforeHook<Bow> {
        public override TriggerScope? Scope => TriggerScope.EachPublish;

        public override int Priority => 5;

        public override Task<Bow> BeforeAsync(IEnvelope<Bow> envelope) {
            lines.Add("publish:5");
            return Task.FromResult(envelope.Message);
        }
    }
}

namespace Bus.Tests.Scopes.Order.Viol {
    using Umpire.Kernels;
    using Umpire.Messages.Contracts;
    using Umpire.Messages.Handlers;

    public sealed class ViolModule : Module;

    public interface IViol : IMessage;

    public sealed record Viol : IViol;

    public sealed class ViolNearPublish(Lines lines) : AfterHook<Viol> {
        public override TriggerScope? Scope => TriggerScope.EachPublish;

        public override Task AfterAsync(IEnvelope<Viol> envelope, IMessageResult outcome) {
            lines.Add("publish");
            return Task.CompletedTask;
        }
    }

    public sealed class ViolWidePipe(Lines lines) : AfterHook<IViol> {
        public override TriggerScope? Scope => TriggerScope.EachPipeline;

        public override Task AfterAsync(IEnvelope<IViol> envelope, IMessageResult outcome) {
            lines.Add("pipe");
            return Task.CompletedTask;
        }
    }

    public sealed class ViolA(Lines lines) : Reaction<Viol> {
        public override Task<Result> HandleAsync(IEnvelope<Viol> envelope) {
            lines.Add("a");
            return Task.FromResult(Result.Success);
        }
    }
}
