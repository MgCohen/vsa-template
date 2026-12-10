namespace Umpire.CheckModel;

using Umpire.Architecture;

public sealed record StoredRule(string Selection, string Verb, TraitTerm? Trait = null);
