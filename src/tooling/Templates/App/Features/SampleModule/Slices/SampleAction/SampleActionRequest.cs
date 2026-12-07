namespace SampleApp.Features.SampleModule.Slices.SampleAction;

using Umpire.Messages.Contracts;

public sealed record SampleActionRequest : IRequest<SampleActionResponse>;
