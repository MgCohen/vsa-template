namespace ViewSpike.Features.Settings.Slices.GetSettings;

using Umpire.Vsa.Contracts.Requests;

public sealed record GetSettingsResponse(string Theme, bool Compact, string Signature, IReadOnlyList<string> Themes)
    : IResponse;
