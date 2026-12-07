namespace Umpire.Messages.Handlers;

using Umpire.Kernels;

static class MessageScan {
    internal static IEnumerable<Type> Handlers(AppTypes types) =>
        types.Declared()
            .Concat(types.Registered().Where(t => !t.ContainsGenericParameters && !t.IsAbstract))
            .Concat(types.OpenRegistered().Where(t => !t.IsAbstract))
            .Where(MessageTypes.IsHandler)
            .Distinct();

    internal static bool IsHandled(AppTypes types, Type message) =>
        Handlers(types)
            .SelectMany(MessageTypes.OfHandler)
            .Any(handled => MessageTypes.Reaches(
                message, handled.ContainsGenericParameters ? handled.GetGenericTypeDefinition() : handled));

    internal static IEnumerable<Type> Messages(AppTypes types) =>
        types.Declared().Where(t => t.IsClass && MessageTypes.IsMessage(t) && InModule(types, t));

    internal static bool InModule(AppTypes types, Type type) =>
        type.Namespace is { } name && types.Modules
            .Select(m => m.GetType().Namespace)
            .OfType<string>()
            .Any(root => name == root || name.StartsWith(root + ".", StringComparison.Ordinal));
}
