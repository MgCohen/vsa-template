namespace SampleApp.Features.SampleModule.Slices.SampleChange;

using Umpire.Vsa.Commands;

public sealed record SampleChangeCommand : ICommand<SampleChangeResult>;
