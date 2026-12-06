namespace ViewSpike.Features.Settings.Slices.SaveSettings;

using Umpire.Vsa.Contracts.Requests;

public sealed record SaveSettingsRequest(string Theme, bool Compact, string Signature) : IRequest<SaveSettingsResponse>;
