namespace ViewSpike.Features.Usage.Slices.GetUsage;

using Umpire.Vsa.Contracts.Requests;

public sealed record GetUsageResponse(int UsedMegabytes, int QuotaMegabytes) : IResponse;
