namespace Umpire.CheckModel;

public sealed record BaseConflict(TypeName Type, TypeName Kept, string KeptSource, TypeName Other, string OtherSource);
