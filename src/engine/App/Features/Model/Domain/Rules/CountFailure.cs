namespace Umpire.CheckModel;

sealed record CountFailure(AppType At, string Text, string Rule);
