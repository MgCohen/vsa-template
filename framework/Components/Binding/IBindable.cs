namespace Umpire.Binding;

// An object that binds to one T. A factory or the binder gets the T and calls Bind.
// The T comes from the factory of T if T has one. Else the scope gives T, for example a scoped presenter.
// Limit: if T also binds to the type of this object, each Bind makes the other one again, with no end.
public interface IBindable<in T> {
    void Bind(T target);
}
