namespace Umpire.CheckModel;

public sealed record Decision(string? Rule, Permission? RulePermission, Access? Access, Permission Default) {
    public Permission Permission => RulePermission ?? Default;
}
