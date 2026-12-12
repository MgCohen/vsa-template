namespace Framework.Tests.Config;

using Umpire.Config;

static class ConfigTables {
    public static T? Get<T>(this UmpireConfig config, string table) where T : class =>
        UmpireConfigReads.Table<T>(config, table, UmpireConfigReads.Modules);
}
