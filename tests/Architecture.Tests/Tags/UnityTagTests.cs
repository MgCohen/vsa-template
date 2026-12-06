namespace TagTests;

using System.Reflection;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Umpire.Architecture;

public sealed class UnityTagTests {
    internal const string Tags = """
        using Umpire.Architecture;

        public abstract record SampleTypeTag : Tag<SampleTypeTag>;
        public abstract record PartTag : Tag<PartTag>;
        public abstract record UseTag : PartTag {
            public static TagSet<UseTag> operator &(UseTag a, UseTag b) => new TagSet<UseTag>().Add(a).Add(b);
        }
        public sealed record Sealed : SampleTypeTag;
        public abstract record Feature : SampleTypeTag;
        public sealed record Billing : Feature;
        public sealed record Self : UseTag;
        public abstract record Gate : UseTag {
            public static Gate Open { get; } = new OpenValue();
            private sealed record OpenValue : Gate;
        }

        public static class Use {
            public static bool Run() {
                TagSet<SampleTypeTag> tags = new Sealed() & new Billing();
                tags &= new Sealed();
                IReadOnlyTagSet<PartTag> parts = new Self() & Gate.Open;
                IReadOnlyTagSet<SampleTypeTag> copy = tags.ToReadOnly();
                var options = new TagSetOptions<UseTag>().One<Self>().Only<Gate>(Gate.Open)
                    with { OnConflict = TagConflict.Replace };
                var checkedTags = new TagSet<UseTag>(options, new Self() & Gate.Open);
                var types = TagTypes.Scan(new[] { typeof(Use).Assembly });
                var read = types.Read<UseTag>(new[] { "self", "gate:open" });
                return tags.Has<Feature>() && copy.Has(new Sealed()) && parts.Count == 2 && tags.Find<Billing>() != null
                    && checkedTags.Validate().Count == 0 && read.Errors.Count == 0;
            }
        }
        """;

    const string DataTag = """
        using System.Collections.Generic;
        using Umpire.Architecture;

        public abstract record SampleTypeTag : Tag<SampleTypeTag>;
        public sealed record Mutable(IReadOnlyList<string> Members) : SampleTypeTag;
        """;

    const string IsExternalInit =
        "namespace System.Runtime.CompilerServices { internal static class IsExternalInit { } }";

    [Test]
    public void The_tag_forms_compile_with_the_CSharp_version_of_Unity_and_no_IsExternalInit() {
        Assert.That(Errors(Tags), Is.Empty);
    }

    [Test]
    public void A_tag_with_data_needs_IsExternalInit_in_Unity() {
        Assert.Multiple(() => {
            Assert.That(Errors(DataTag), Has.Some.StartsWith("CS0518"));
            Assert.That(Errors(DataTag, IsExternalInit), Is.Empty);
        });
    }

    internal static Assembly Load(string source) {
        using var stream = new MemoryStream();
        var result = Compile(source).Emit(stream);
        Assert.That(result.Success, Is.True);
        return Assembly.Load(stream.ToArray());
    }

    static IReadOnlyList<string> Errors(params string[] sources) {
        var errors = Compile(sources).GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error);
        return [.. errors.Select(d => $"{d.Id}: {d.GetMessage()}")];
    }

    static CSharpCompilation Compile(params string[] sources) {
        var options = new CSharpParseOptions(LanguageVersion.CSharp9);
        return CSharpCompilation.Create(
            $"UnityTags{Guid.NewGuid():N}",
            sources.Select(source => CSharpSyntaxTree.ParseText(source, options)),
            [.. NetStandard(), MetadataReference.CreateFromFile(typeof(Tag).Assembly.Location)],
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
    }

    static IEnumerable<MetadataReference> NetStandard() {
        var packages = Environment.GetEnvironmentVariable("NUGET_PACKAGES")
            ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".nuget", "packages");
        var folder = Path.Combine(packages, "netstandard.library", "2.0.3", "build", "netstandard2.0", "ref");
        return Directory.GetFiles(folder, "*.dll").Select(path => MetadataReference.CreateFromFile(path));
    }
}
