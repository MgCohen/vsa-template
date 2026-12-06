namespace Umpire.Vsa.Presenters;

public sealed record ItemAction(Op Op, Func<Task> RunAsync);
