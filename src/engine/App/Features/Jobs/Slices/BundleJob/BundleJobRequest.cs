namespace Jobs.Slices.BundleJob;

using Operations.Contracts.Requests;

public sealed record BundleJobRequest(string Bin = "", string Sources = "") : JobRequest<BundleJobReport>("", Bin) {
    public static string Name => "bundle";
}
