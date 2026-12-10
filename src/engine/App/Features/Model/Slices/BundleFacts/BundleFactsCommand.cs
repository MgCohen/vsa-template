namespace Model.Slices.BundleFacts;

using Umpire.Vsa.Commands;

public sealed record BundleFactsCommand(string Sources, string Output) : ICommand<BundleFactsResult>;
