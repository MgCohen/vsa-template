namespace Engine.Tests;

using System.Text.Encodings.Web;
using System.Text.Json;

using Facts.Infrastructure.Json;
using Microsoft.Extensions.DependencyInjection;
using Umpire.Architecture;
using UmpireEngine;

[Parallelizable(ParallelScope.Self)]
public sealed class TypeRefTests {
    static readonly JsonSerializerOptions options = new() {
        Converters = { new TypeRefConverter() },
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    [TestCase("Notes.Features.Notebook.NotebookModule, Notes", "Notes.Features.Notebook.NotebookModule", "Notes")]
    [TestCase("Ns.Outer+Inner, Asm", "Ns.Outer+Inner", "Asm")]
    [TestCase("Ns.Handler`2, Asm.Core", "Ns.Handler`2", "Asm.Core")]
    [TestCase("Ns.Outer`1+Inner`1, Asm", "Ns.Outer`1+Inner`1", "Asm")]
    [TestCase("Global, Asm", "Global", "Asm")]
    public void A_type_ref_parses_and_formats_its_text(string text, string fullName, string assembly) {
        var parsed = TypeRef.Parse(text);

        Assert.That(parsed, Is.EqualTo(new TypeRef(fullName, assembly)));
        Assert.That(parsed.ToString(), Is.EqualTo(text));
    }

    [TestCase("Ns.Outer+Inner, Asm", "Inner", "Outer.Inner", "Ns")]
    [TestCase("Ns.Sub.Handler`2, Asm", "Handler`2", "Handler`2", "Ns.Sub")]
    [TestCase("Global, Asm", "Global", "Global", "")]
    public void A_type_ref_gives_its_name_and_namespace(string text, string name, string display, string ns) {
        var type = TypeRef.Parse(text);

        Assert.That((type.Name, type.Display, type.Namespace), Is.EqualTo((name, display, ns)));
    }

    [TestCase("Ns.Name")]
    [TestCase(", Asm")]
    [TestCase("Ns.Name, ")]
    public void A_text_with_no_name_or_no_assembly_is_not_a_type_ref(string text) =>
        Assert.Throws<FormatException>(() => TypeRef.Parse(text));

    [Test]
    public void A_type_ref_is_one_JSON_string() {
        var type = new TypeRef("Ns.Outer`1+Inner", "Asm");

        var json = JsonSerializer.Serialize(new[] { type }, options);

        Assert.That(json, Is.EqualTo("[\"Ns.Outer`1+Inner, Asm\"]"));
        Assert.That(JsonSerializer.Deserialize<TypeRef[]>(json, options), Is.EqualTo(new[] { type }));
    }

    [TestCase("\"Ns.Name\"")]
    [TestCase("42")]
    public void A_JSON_value_that_is_not_a_type_ref_text_is_an_error(string json) =>
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<TypeRef>(json, options));

    [Test]
    public void The_engine_json_files_read_a_type_ref() {
        var host = new EngineConsoleHost(["jobs", "check"]);
        try {
            var services = HostBuilds.Build(host, new EngineApp(), RunEngineTests.EngineModules());

            var files = services.GetRequiredService<JsonFiles>();

            Assert.That(files.Read<TypeRef>("\"Ns.Name, Asm\""), Is.EqualTo(TypeRef.Parse("Ns.Name, Asm")));
        } finally {
            host.Dispose();
        }
    }
}
