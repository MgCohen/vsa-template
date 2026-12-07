namespace SampleApp.Features.SampleModule.Slices.GetStatus;

using Umpire.Messages.Contracts;

public sealed record GetStatusResponse(string Module, string Status) : IResponse;
