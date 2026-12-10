namespace Arena.Slices.Finisher;

using Umpire.Vsa.Commands;

public abstract class FinisherHandler<TCommand> : CommandHandler<TCommand, int> where TCommand : FinisherMove;
