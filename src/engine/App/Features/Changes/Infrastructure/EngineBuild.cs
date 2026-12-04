namespace Changes.Infrastructure;

using System.Reflection;

public static class EngineBuild {
    public static string Id() => string.Join(",", new[] { typeof(EngineBuild).Assembly, Assembly.GetEntryAssembly() }
        .OfType<Assembly>()
        .Distinct()
        .Select(assembly => assembly.ManifestModule.ModuleVersionId.ToString()));
}
