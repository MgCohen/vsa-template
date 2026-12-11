namespace Umpire.Messages.Handlers;

using Umpire.Kernels;
using Umpire.Messages.Contracts;
using Umpire.Utility;

static class MessageTypes {
    internal static bool IsHandler(Type type) =>
        HandlerContracts(type).Length > 0
        || (Implements(type, typeof(IHandler<>)) ? throw NotAHandler(type) : false);

    internal static void StopIfMarkerOnly(Type type) {
        if (HandlerContracts(type).Length == 0 && Implements(type, typeof(IHandler<>))) {
            throw NotAHandler(type);
        }
    }

    internal static IReadOnlyList<Type> OfHandler(Type handler) {
        Type[] messages = [.. HandlerContracts(handler).Select(i => i.GetGenericArguments()[0])];
        return messages.Length > 0 ? messages : throw NotAHandler(handler);
    }

    internal static Type ResponseOfHandler(Type handler, Type message) =>
        HandlerContracts(handler)
            .Where(i => i.GetGenericArguments()[0] == message)
            .Select(i => i.GetGenericArguments()[1])
            .FirstOrDefault()
        ?? throw new InvalidOperationException($"{handler.FullName} does not implement IHandler<{message.Name}, TResponse>.");

    internal static bool Reaches(Type from, Type to) {
        if (from == to) {
            return true;
        }
        if (!to.IsGenericTypeDefinition) {
            return !from.ContainsGenericParameters && to.IsAssignableFrom(from);
        }
        return Lineage(from).Any(t => t.IsGenericType && t.GetGenericTypeDefinition() == to);
    }

    internal static bool IsMessage(Type type) => Reaches(type, typeof(IMessage<>));

    internal static Type? ResponseOf(Type message) {
        var responses = Lineage(message)
            .Where(t => t.IsGenericType && t.GetGenericTypeDefinition() == typeof(IMessage<>))
            .Select(t => t.GetGenericArguments()[0])
            .Distinct()
            .ToList();
        return responses.Count switch {
            1 => responses[0],
            0 => null,
            _ => throw new InvalidOperationException(
                $"{message.FullName} is a message with {responses.Count} responses: "
                + string.Join(", ", responses.Select(r => r.Name)) + ". A message implements IMessage<TResponse> one time."),
        };
    }

    internal static Type OfStep(Type step, Type typedStepBase) => ArgumentOf(step, typedStepBase) ?? typeof(object);

    internal static bool DerivesFrom(Type type, Type baseType) =>
        baseType.IsAssignableFrom(type)
        || ClosedBase.OfSelfOrBase(type, baseType) is not null
        || (baseType.IsInterface && ClosedBase.InterfaceOf(type, baseType) is not null);

    internal static bool Applies(Type part, Type message) => part.IsAssignableFrom(message);

    internal static bool IsNarrower(Type message, Type than) => message != than && Reaches(message, than);

    internal static List<T> Narrowest<T>(IReadOnlyList<T> items, Func<T, Type> messageOf) =>
        [.. items.Where(item => !items.Any(other => IsNarrower(messageOf(other), messageOf(item))))];

    internal static List<T> NearestFirst<T>(IEnumerable<T> items, Func<T, Type> messageOf) {
        var list = items.ToList();
        return [.. list
            .OrderByDescending(item => list.Count(other => IsNarrower(messageOf(item), messageOf(other))))
            .ThenBy(item => messageOf(item).FullName, StringComparer.Ordinal)];
    }

    internal static IEnumerable<T> NearestPerDefinition<T>(
        IEnumerable<T> nearestFirst, Func<T, Type> typeOf, Func<T, Type> messageOf) =>
        nearestFirst
            .GroupBy(item => DefinitionOf(typeOf(item)))
            .SelectMany(group => Narrowest(group.ToList(), messageOf))
            .GroupBy(typeOf)
            .Select(group => group.First());

    internal static IEnumerable<Type> Closed(Type open, Type pattern, Type message) =>
        OpenGenerics.ForMessage(open, pattern, message);

    internal static IEnumerable<string> CloseFailures(Type open, Type pattern, Type message) =>
        OpenGenerics.MessageShapesOf(pattern, message)
            .Select(shape => OpenGenerics.Arguments(open, pattern, shape) is { } arguments
                && OpenGenerics.Unmet(open, arguments) is { } unmet
                    ? $"{OpenGenerics.NameOf(open)} cannot close for {message.Name}: {unmet}."
                    : null)
            .OfType<string>();

    internal static void CheckOpenHandler(Type open) {
        if (!OfHandler(open).Any(pattern => OpenGenerics.UsesEachParameter(open, pattern))) {
            throw new InvalidOperationException(
                $"{OpenGenerics.NameOf(open)} cannot close from a message: its message type does not use "
                + "each of its type parameters. Put each type parameter in the message type, "
                + "or list a closed handler.");
        }
    }

    static Type[] HandlerContracts(Type type) =>
        [.. type.GetInterfaces().Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IHandler<,>))];

    static bool Implements(Type type, Type openContract) =>
        type.GetInterfaces().Any(i => i.IsGenericType && i.GetGenericTypeDefinition() == openContract);

    static InvalidOperationException NotAHandler(Type type) =>
        new(Implements(type, typeof(IHandler<>))
            ? $"{type.FullName} implements IHandler<TMessage> only, so the bus cannot call it. "
                + "A handler implements IHandler<TMessage, TResponse>, directly or through a handler base."
            : $"{type.FullName} is not a handler. "
                + "A handler implements IHandler<TMessage, TResponse>, directly or through a handler base.");

    static IEnumerable<Type> Lineage(Type type) {
        for (var current = type; current is not null; current = current.BaseType) {
            yield return current;
        }
        foreach (var contract in type.GetInterfaces()) {
            yield return contract;
        }
    }

    static Type DefinitionOf(Type type) => type.IsConstructedGenericType ? type.GetGenericTypeDefinition() : type;

    static Type? ArgumentOf(Type type, Type genericBase) => ClosedBase.OfSelfOrBase(type, genericBase)?.GetGenericArguments()[0];
}
