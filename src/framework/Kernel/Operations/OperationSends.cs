namespace Umpire.Kernels;

using Microsoft.Extensions.DependencyInjection;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;

public static class OperationSends {
    public const string NoConverterCode = "operation.no_converter";

    public static Task<IMessageResult> SendAsync(
        this IServiceProvider scope, Operation operation, CancellationToken ct = default) =>
        scope.SendAsync(operation, admit: null, ct);

    public static async Task<IMessageResult> SendAsync(
        this IServiceProvider scope, Operation operation, Func<Type, Error?>? admit, CancellationToken ct = default) {
        if (scope.GetService<IOperationConverter>() is not { } converter) {
            return (Result<Unit>)new Error(NoConverterCode,
                $"The app has no operation converter, so '{operation.Name}' has no message. Its kernel registers one.");
        }
        if (admit is not null && converter.MessageOf(operation.Name) is { } message && admit(message) is { } refused) {
            return (Result<Unit>)refused;
        }
        var converted = converter.Convert(operation);
        if (converted.Error is { } error) {
            return (Result<Unit>)error;
        }
        return await scope.GetRequiredService<Bus>().PublishObject(converted.Value, ct).ConfigureAwait(false);
    }

    public static string? NoConverterWarning(IServiceProvider services) =>
        services.GetService<IOperationConverter>() is null
            ? "The app has no operation converter, so a host cannot reach its messages. The kernel of the app registers one."
            : null;
}
