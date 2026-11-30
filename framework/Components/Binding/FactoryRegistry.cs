namespace Umpire.Binding;

// The factories of one service collection, by product type. AddFactory fills it, and the binder reads it.
// Each entry is a function that a generic AddFactory call made, so the binder closes no generic type at run time.
sealed class FactoryRegistry {
    readonly Dictionary<Type, Func<IServiceProvider, object>> creators = [];
    readonly Dictionary<Type, Func<IServiceProvider, object, object>> argumentCreators = [];

    public void Add(Type product, Func<IServiceProvider, object> create) {
        if (!creators.ContainsKey(product)) {
            creators.Add(product, create);
        }
    }

    public void Add(Type product, Func<IServiceProvider, object, object> create) {
        if (!argumentCreators.ContainsKey(product)) {
            argumentCreators.Add(product, create);
        }
    }

    public Func<IServiceProvider, object>? Creator(Type product) =>
        creators.TryGetValue(product, out var create) ? create : null;

    public Func<IServiceProvider, object, object>? ArgumentCreator(Type product) =>
        argumentCreators.TryGetValue(product, out var create) ? create : null;
}
