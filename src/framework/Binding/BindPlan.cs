namespace Umpire.Binding;

using System.Reflection;
using System.Runtime.ExceptionServices;

// The IBindable<T> of one object type, found one time with reflection. The call uses the method of the closed
// interface that the type implements, so it needs no MakeGenericType and no MakeGenericMethod.
sealed class BindPlan {
    static readonly Dictionary<Type, BindPlan?> plans = [];

    readonly MethodInfo bind;

    BindPlan(Type target, MethodInfo bind) {
        Target = target;
        this.bind = bind;
    }

    public Type Target { get; }

    // Null if the type is not IBindable<T>.
    public static BindPlan? Of(Type type) {
        lock (plans) {
            if (!plans.TryGetValue(type, out var plan)) {
                plan = Find(type);
                plans.Add(type, plan);
            }
            return plan;
        }
    }

    public void Invoke(object target, object bound) {
        try {
            bind.Invoke(target, [bound]);
        } catch (TargetInvocationException e) when (e.InnerException is not null) {
            ExceptionDispatchInfo.Capture(e.InnerException).Throw();
        }
    }

    static BindPlan? Find(Type type) {
        BindPlan? found = null;
        foreach (var contract in type.GetInterfaces()) {
            if (!contract.IsGenericType || contract.GetGenericTypeDefinition() != typeof(IBindable<>)) {
                continue;
            }
            if (found is not null) {
                throw new InvalidOperationException(
                    $"{type.FullName} implements IBindable<T> two times. An object binds to one type only.");
            }
            found = new BindPlan(contract.GetGenericArguments()[0], contract.GetMethod(nameof(IBindable<object>.Bind))!);
        }
        return found;
    }
}
