namespace Umpire.Architecture;

public abstract record TraitTerm {
    public abstract string Text { get; }

    public virtual bool ReadsNestedTypes => false;

    public sealed override string ToString() => Text;

    internal virtual string Inside(TraitTerm join) => Text;
}
