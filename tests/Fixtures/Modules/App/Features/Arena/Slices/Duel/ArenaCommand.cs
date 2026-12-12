namespace Arena.Slices.Duel;

using Umpire.Messages.Contracts;

public abstract record ArenaCommand<TResult> : ArenaMove, ICommand<TResult>;
