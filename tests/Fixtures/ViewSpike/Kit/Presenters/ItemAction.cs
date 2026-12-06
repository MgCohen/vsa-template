namespace ViewKit.Presenters;

public sealed record ItemAction(Op Op, Func<Task> RunAsync);
