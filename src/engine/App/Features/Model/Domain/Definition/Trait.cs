namespace Umpire.CheckModel;

public abstract record Trait {
    public abstract string Text { get; }

    public virtual bool ReadsNestedTypes => false;

    public sealed override string ToString() => Text;

    internal virtual string Inside(Trait join) => Text;
}
