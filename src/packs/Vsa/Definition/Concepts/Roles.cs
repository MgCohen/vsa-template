namespace Umpire.Vsa.Definition;

using Umpire.Architecture;

public abstract record Contract : Layer;

public abstract record Handler : Layer;

public abstract record Hook : Handler {
    public override string NameEndsWith => "Hook";
}
