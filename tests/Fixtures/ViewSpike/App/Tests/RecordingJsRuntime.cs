namespace ViewSpike.Tests;

using Microsoft.JSInterop;

public sealed class RecordingJsRuntime : IJSRuntime {
    public List<string> Calls { get; } = [];

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) =>
        InvokeAsync<TValue>(identifier, CancellationToken.None, args);

    public ValueTask<TValue> InvokeAsync<TValue>(
        string identifier, CancellationToken cancellationToken, object?[]? args) {
        Calls.Add($"{identifier}: {string.Join(", ", args ?? [])}");
        return ValueTask.FromResult(default(TValue)!);
    }
}
