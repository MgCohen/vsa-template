namespace Composition.Tests.Pipeline.Gated;

using Umpire.Messages.Contracts;

public interface IGated : IMessage;

public interface IOpen;

public sealed record Opened : IGated, IOpen;

public sealed record Shut : IGated;

public interface IGatedReaction : IHandler<IGated>;

public interface ILeftGate : IMessage;

public interface IRightGate : IMessage;

public sealed record BothGates : ILeftGate, IRightGate;

public interface IFirstGateReaction : IHandler<BothGates>;

public interface ISecondGateReaction : IHandler<BothGates>;
