namespace Umpire.CheckModel;

public sealed record LoadedRule(int Index, Subjects Subjects, IVerb Verb, Subjects? Targets);
