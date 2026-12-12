namespace Umpire.Messages.Handlers;

using System.Collections.Concurrent;
using Umpire.Kernels;

sealed class HandledMessages(AppTypes types) {
    readonly Lazy<IReadOnlyList<Type>> handled = new(() => [.. MessageScan.Handlers(types)
        .SelectMany(MessageTypes.OfHandler)
        .SelectMany(Open)
        .Distinct()]);

    readonly ConcurrentDictionary<Type, bool> known = new();

    public bool Contains(Type message) =>
        known.GetOrAdd(message, type => handled.Value.Any(handledType => MessageTypes.Reaches(type, handledType)));

    static IEnumerable<Type> Open(Type message) =>
        message.IsGenericParameter ? message.GetGenericParameterConstraints()
        : message.ContainsGenericParameters ? [message.GetGenericTypeDefinition()]
        : [message];
}
