namespace Operations.Domain.Shared;

using Umpire.Architecture;

// The one finding record of all jobs and checks. Subject: the type that the check examines, if any.
public sealed record Finding(
    string Code, FindingSeverity Severity, string Message, string? File = null, int? Line = null, int? Column = null, int? Length = null,
    TypeRef? Subject = null);
