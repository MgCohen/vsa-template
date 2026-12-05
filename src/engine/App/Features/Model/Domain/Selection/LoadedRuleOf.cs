namespace Umpire.CheckModel;

public sealed record LoadedRule<TVerb>(int Index, Subjects Subjects, TVerb Verb, Subjects? Targets, string Text) where TVerb : IVerb;
