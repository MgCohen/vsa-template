namespace SampleApp.Features.SampleModule.Slices.SampleChange;

using Umpire.Messages.Contracts;

public sealed record SampleChangeCommand : ICommand<SampleChangeResult>;
