namespace Umpire.Binding;

// Binds each IBindable<T> object to a T from the scope of this binder.
sealed class Binder(IServiceProvider provider, FactoryRegistry registry) : IBinder {
    public void Bind(object target) {
        if (target is null || BindPlan.Of(target.GetType()) is not { } plan) {
            return;
        }
        var bound = registry.Creator(plan.Target) is { } create
            ? create(provider)
            : provider.GetService(plan.Target) ?? throw new InvalidOperationException(
                $"{target.GetType().FullName} binds to {plan.Target.FullName}, but {plan.Target.Name} has no factory "
                + $"and no registration. Call AddFactory<{plan.Target.Name}>() or register it.");
        plan.Invoke(target, bound);
    }

    public void Bind(object target, object arg) {
        if (target is null || BindPlan.Of(target.GetType()) is not { } plan) {
            return;
        }
        var create = registry.ArgumentCreator(plan.Target) ?? throw new InvalidOperationException(
            $"{target.GetType().FullName} binds to {plan.Target.FullName} with an argument, but {plan.Target.Name} "
            + $"has no factory with an argument. Call AddFactory<TArg, {plan.Target.Name}>(create).");
        plan.Invoke(target, create(provider, arg));
    }
}
