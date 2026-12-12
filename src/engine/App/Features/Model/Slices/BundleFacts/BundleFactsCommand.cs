namespace Model.Slices.BundleFacts;

using Umpire.Messages.Contracts;

public sealed record BundleFactsCommand(string Sources, string Output) : ICommand<BundleFactsResult>;
