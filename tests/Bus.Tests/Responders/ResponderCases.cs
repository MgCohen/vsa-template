namespace Bus.Tests.Responders.R1 {
    using Umpire.Kernels;
    using Umpire.Messages.Contracts;

    public sealed class R1Module : Module;

    public record Answer : IMessage<int>;

    public interface ITextAnswer : IMessage<string>;

    public sealed record TwoAnswers : Answer, ITextAnswer;
}

namespace Bus.Tests.Responders.R2Nearest {
    using Umpire.Kernels;
    using Umpire.Messages.Contracts;

    public sealed class R2NearestModule : Module;

    public record Root : IMessage<string>;

    public record Middle : Root;

    public sealed record Leaf : Middle;

    public sealed class RootResponder : Responder<Root, string> {
        public override Task<Result<string>> HandleAsync(IEnvelope<Root> envelope) =>
            Task.FromResult<Result<string>>(nameof(RootResponder));
    }

    public sealed class MiddleResponder : Responder<Middle, string> {
        public override Task<Result<string>> HandleAsync(IEnvelope<Middle> envelope) =>
            Task.FromResult<Result<string>>(nameof(MiddleResponder));
    }
}

namespace Bus.Tests.Responders.R2Distance {
    using Umpire.Kernels;
    using Umpire.Messages.Contracts;

    public sealed class R2DistanceModule : Module;

    public record First : IMessage<int>;

    public record Second : First;

    public interface IMarked : IMessage<int>;

    public sealed record Third : Second, IMarked;

    public sealed class FirstResponder : Responder<First, int> {
        public override Task<Result<int>> HandleAsync(IEnvelope<First> envelope) => Task.FromResult<Result<int>>(1);
    }

    public sealed class MarkedResponder : Responder<IMarked, int> {
        public override Task<Result<int>> HandleAsync(IEnvelope<IMarked> envelope) => Task.FromResult<Result<int>>(2);
    }
}

namespace Bus.Tests.Responders.R2StartTie {
    using Umpire.Kernels;
    using Umpire.Messages.Contracts;

    public sealed class R2StartTieModule : Module;

    public interface ILeftOrder : IMessage<int>;

    public interface IRightOrder : IMessage<int>;

    public sealed record TiedOrder : ILeftOrder, IRightOrder;

    public sealed class LeftOrderResponder : Responder<ILeftOrder, int> {
        public override Task<Result<int>> HandleAsync(IEnvelope<ILeftOrder> envelope) => Task.FromResult<Result<int>>(1);
    }

    public sealed class RightOrderResponder : Responder<IRightOrder, int> {
        public override Task<Result<int>> HandleAsync(IEnvelope<IRightOrder> envelope) => Task.FromResult<Result<int>>(2);
    }
}

namespace Bus.Tests.Responders.R2PublishTie {
    using Umpire.Kernels;
    using Umpire.Messages.Contracts;

    public sealed class R2PublishTieModule : Module;

    public interface ILeftCount : IMessage<int>;

    public interface IRightCount : IMessage<int>;

    public sealed class LeftCountResponder : Responder<ILeftCount, int> {
        public override Task<Result<int>> HandleAsync(IEnvelope<ILeftCount> envelope) => Task.FromResult<Result<int>>(1);
    }

    public sealed class RightCountResponder : Responder<IRightCount, int> {
        public override Task<Result<int>> HandleAsync(IEnvelope<IRightCount> envelope) => Task.FromResult<Result<int>>(2);
    }
}

namespace Bus.Tests.R2Unseen {
    using Bus.Tests.Responders.R2PublishTie;

    public sealed record UnseenTie : ILeftCount, IRightCount;
}

namespace Bus.Tests.Responders.R3 {
    using Umpire.Kernels;
    using Umpire.Messages.Contracts;

    public sealed class R3Module : Module;

    public sealed record Rang : IMessage;

    public sealed class FirstRangReaction(Lines lines) : Reaction<Rang> {
        public override Task<Result> HandleAsync(IEnvelope<Rang> envelope) {
            lines.Add(nameof(FirstRangReaction));
            return Task.FromResult(Result.Success);
        }
    }

    public sealed class SecondRangReaction(Lines lines) : Reaction<Rang> {
        public override Task<Result> HandleAsync(IEnvelope<Rang> envelope) {
            lines.Add(nameof(SecondRangReaction));
            return Task.FromResult(Result.Success);
        }
    }

    public sealed class ThirdRangReaction(Lines lines) : Reaction<Rang> {
        public override Task<Result> HandleAsync(IEnvelope<Rang> envelope) {
            lines.Add(nameof(ThirdRangReaction));
            return Task.FromResult(Result.Success);
        }
    }
}

namespace Bus.Tests.Responders.R4 {
    using Umpire.Kernels;
    using Umpire.Messages.Contracts;

    public sealed class R4Module : Module;

    public sealed record Asked : IMessage<int>;

    public sealed class AskedReaction(Lines lines) : Reaction<Asked> {
        public override Task<Result> HandleAsync(IEnvelope<Asked> envelope) {
            lines.Add(nameof(AskedReaction));
            return Task.FromResult(Result.Success);
        }
    }
}

namespace Bus.Tests.Responders.R5 {
    using Umpire.Kernels;
    using Umpire.Messages.Contracts;

    public sealed class R5Module : Module;

    public sealed record Ignored : IMessage;

    public sealed record IgnoredQuestion : IMessage<int>;
}
