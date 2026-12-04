namespace Model.Slices.BundleFacts;

using Umpire.Vsa.Contracts.Commands;

public sealed record BundleFactsCommand(string Sources, string Output) : ICommand<BundleFactsResult>;
