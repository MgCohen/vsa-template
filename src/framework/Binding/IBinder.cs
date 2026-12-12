namespace Umpire.Binding;

// Binds an object that the container did not make, for example a copy of a Unity prefab.
// If the object is not IBindable<T>, Bind does nothing.
public interface IBinder {
    // Gets the T from the factory of T, else from the scope of this binder.
    void Bind(object target);

    // Gets the T from the factory of T with this argument (AddFactory<TArg, T>).
    void Bind(object target, object arg);
}
