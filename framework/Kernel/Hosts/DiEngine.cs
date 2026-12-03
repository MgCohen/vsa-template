namespace Umpire.Kernels;

using System.Linq.Expressions;
using System.Reflection;
using Microsoft.Extensions.DependencyInjection;

// The DI engine of the providers that AppHost builds.
// A runtime with no JIT (Unity IL2CPP) runs Expression.Compile in the System.Linq.Expressions interpreter. The
// netstandard2.0 build of Microsoft.Extensions.DependencyInjection does not check this. It always uses its dynamic
// engine, which compiles an expression tree for a service after its second resolve. On IL2CPP the interpreted lock of a
// scoped resolve throws SynchronizationLockException (vsa-template#458). The other DI builds use the reflection
// engine when the runtime cannot compile code. This class does the same for the netstandard2.0 build.
static class DiEngine {
    const string RuntimeEngine = "Microsoft.Extensions.DependencyInjection.ServiceLookup.RuntimeServiceProviderEngine";

    static readonly Lazy<bool> Interpreted = new(CompileIsInterpreted);

    // Gives the provider the reflection engine if Expression.Compile is interpreted. Else it does nothing.
    internal static void UseReflectionIfInterpreted(ServiceProvider provider) {
        if (Interpreted.Value) {
            UseReflection(provider);
        }
    }

    // Uses internal members of the DI package. It throws if a DI update or a linker removes them: a later failure in a
    // scoped resolve is harder to find. A Unity player keeps RuntimeServiceProviderEngine with a link.xml.
    internal static void UseReflection(ServiceProvider provider) {
        var engine = typeof(ServiceProvider).Assembly.GetType(RuntimeEngine)
            ?.GetProperty("Instance", BindingFlags.Static | BindingFlags.Public)?.GetValue(null)
            ?? throw new InvalidOperationException(
                $"{RuntimeEngine} not found. Keep it in the player (link.xml), or check the DI version.");
        var field = typeof(ServiceProvider).GetField("_engine", BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("ServiceProvider._engine not found. Check the DI version.");
        field.SetValue(provider, engine);
    }

    // The interpreter gives a delegate whose target is a LightLambda. A JIT gives a delegate of a DynamicMethod.
    static bool CompileIsInterpreted() =>
        Expression.Lambda<Func<int>>(Expression.Constant(0)).Compile().Target?.GetType().Name == "LightLambda";
}
