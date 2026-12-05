namespace Umpire.CheckModel;

public sealed record LoadedRule(int Index, Subjects Subjects, IVerb Verb, Subjects? Targets, string Text) {
    public LoadedRule<TVerb> As<TVerb>() where TVerb : IVerb => new(Index, Subjects, (TVerb)Verb, Targets, Text);
}
