namespace ViewSpike.Features.Usage.Infrastructure;

public sealed class UsageMeter {
    public int UsedMegabytes { get; } = 42;
    public int QuotaMegabytes { get; } = 100;
}
