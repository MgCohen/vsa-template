namespace Resources.Slices.ChangeResource;

using Resources.Domain.Shared;
using Umpire.Messages.Contracts;

public sealed record ChangeResourceCommand(ResourceKey Resource, int Delta) : ICommand<ChangeResourceResult>;
