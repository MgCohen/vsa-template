namespace Composition.Tests.Bus.Settings;

using Composition.Tests.Bus.Scoped;
using Umpire.Kernels;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;

public sealed class SettingsModule : Module;

public interface IGong : IMessage;

public sealed record Gong : IGong;

public sealed class GongThrows(ScopeLines lines) : LoggedReaction<Gong>(lines, "throw") {
    public override Task<Result> HandleAsync(IEnvelope<Gong> envelope) {
        base.HandleAsync(envelope);
        throw new InvalidOperationException("gong");
    }
}

public sealed class GongOk(ScopeLines lines) : LoggedReaction<Gong>(lines, "ok");

public sealed class GongWide(ScopeLines lines) : LoggedReaction<IGong>(lines, "wide");

public sealed record Clang : ICommand<int>;

public sealed class ClangResponder(ScopeLines lines) : Composition.Tests.Pipeline.ITestHandler<Clang, int> {
    public Task<Result<int>> HandleAsync(IEnvelope<Clang> envelope) {
        lines.Lines.Add("responder");
        throw new InvalidOperationException("clang");
    }
}

public interface INoteBase : IMessage;

public interface INote : INoteBase;

public interface INoMark;

public sealed record Note(int Pitch) : INote;

public sealed class NoteUp : BeforeHook<Note> {
    public override Task<Note> BeforeAsync(IEnvelope<Note> envelope) =>
        Task.FromResult(envelope.Message with { Pitch = envelope.Message.Pitch + 1 });
}

public sealed class NoteFirst(ScopeLines lines) : Composition.Tests.Pipeline.ITestReaction<Note> {
    public Task<Result> HandleAsync(IEnvelope<Note> envelope) {
        lines.Lines.Add($"first:{envelope.Message.Pitch}");
        return Task.FromResult(Result.Success);
    }
}

public sealed class NoteWide(ScopeLines lines) : Composition.Tests.Pipeline.ITestReaction<INote> {
    public Task<Result> HandleAsync(IEnvelope<INote> envelope) {
        lines.Lines.Add($"wide:{((Note)envelope.Message).Pitch}");
        return Task.FromResult(Result.Success);
    }
}

public sealed class NoteBase(ScopeLines lines) : Composition.Tests.Pipeline.ITestReaction<INoteBase> {
    public Task<Result> HandleAsync(IEnvelope<INoteBase> envelope) {
        lines.Lines.Add($"base:{((Note)envelope.Message).Pitch}");
        return Task.FromResult(Result.Success);
    }
}

public sealed record Lone : IMessage;

public sealed class LoneHandler(ScopeLines lines) : LoggedReaction<Lone>(lines, "lone");

public sealed class LoneTag(ScopeLines lines) : BeforeStep {
    public override Task<object> BeforeAsync(Envelope envelope) {
        lines.Lines.Add("tag");
        return Task.FromResult(envelope.Message);
    }
}
