namespace CheckModel.Tests;

using Api = Umpire.Architecture;

sealed record PartOptions(
    Api.Permission DefaultPermission,
    Api.Boundary Boundary,
    Api.SameConcept SameConcept,
    Api.Depth Depth,
    Api.Access Access,
    Api.Presence Presence);
