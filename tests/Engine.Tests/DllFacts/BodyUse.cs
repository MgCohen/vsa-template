namespace Facts.Infrastructure;

using Facts.Domain.Shared;

sealed record BodyUse(TypeName Target, int Offset);
