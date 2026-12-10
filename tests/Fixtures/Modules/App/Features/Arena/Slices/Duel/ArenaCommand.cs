namespace Arena.Slices.Duel;

using Umpire.Vsa.Commands;

public abstract record ArenaCommand<TResult> : ArenaMove, ICommand<TResult>;
