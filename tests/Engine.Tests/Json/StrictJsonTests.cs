namespace Engine.Tests;

using Facts.Infrastructure.Json;
using Microsoft.Extensions.DependencyInjection;
using Umpire.Architecture;
using Umpire.CheckModel;

[Parallelizable(ParallelScope.Self)]
public sealed class StrictJsonTests {
    const string Id = "\"id\":{\"project\":\"Sample\"}";
    const string Body = "\"version\":11,\"notCompiled\":[],\"filesWithNoType\":[],\"types\":[]";

    [Test]
    public void A_facts_file_with_an_id_reads() =>
        Assert.That(FactsText.Document("{" + Id + "," + Body + "}").Id, Is.EqualTo(new FactsId("Sample")));

    [TestCase("{" + Body + "}")]
    [TestCase("{\"id\":null," + Body + "}")]
    [TestCase("{\"id\":{}," + Body + "}")]
    [TestCase("{\"id\":{\"project\":null}," + Body + "}")]
    public void A_facts_file_with_no_id_or_no_project_fails(string text) =>
        Assert.That(() => FactsText.Document(text), Throws.TypeOf<FormatException>());

    [TestCase("{" + Id + "," + Body + ",\"extra\":1}")]
    [TestCase("{\"id\":{\"project\":\"Sample\",\"extra\":1}," + Body + "}")]
    public void A_facts_file_with_an_unknown_field_fails(string text) =>
        Assert.That(() => FactsText.Document(text), Throws.TypeOf<FormatException>().With.Message.Contains("extra"));

    [TestCase("{\"version\":11,\"version\":11}")]
    [TestCase("{" + Id + "," + Body + ",\"types\":[]}")]
    public void A_facts_file_with_a_duplicate_key_fails(string text) =>
        Assert.That(() => FactsText.Document(text), Throws.TypeOf<FormatException>());

    [Test]
    public void A_definition_file_with_a_duplicate_key_is_a_format_error() =>
        Assert.That(() => Umpire.CheckModel.DefinitionFiles.IsCurrent(JsonFiles.Parse("{\"data\":{},\"data\":{}}")),
            Throws.TypeOf<FormatException>());

    [TestCase("{\"version\":7}")]
    [TestCase("{\"version\":8}")]
    [TestCase("{\"version\":9}")]
    [TestCase("{\"version\":10}")]
    [TestCase("[]")]
    [TestCase("{\"version\":\"8\"}")]
    public void A_facts_file_of_another_version_fails(string text) =>
        Assert.That(() => FactsText.Document(text), Throws.TypeOf<FormatException>().With.Message.Contains("version"));

    [Test]
    public void The_default_json_files_read_a_type_tag() =>
        Assert.That(JsonFiles.Default.Read<Umpire.Architecture.ITag>("\"kind:class\""), Is.EqualTo(TypeTag.Kind.Class));

    [TestCase("", "Asm")]
    [TestCase("Ns.Name", "")]
    public void A_type_ref_with_no_name_or_no_assembly_fails(string fullName, string assembly) =>
        Assert.Throws<ArgumentException>(() => _ = new TypeRef(fullName, assembly));

    [Test]
    public void A_type_ref_copy_with_no_assembly_fails() =>
        Assert.Throws<ArgumentException>(() => _ = new TypeRef("Ns.Name", "Asm") with { Assembly = "" });

    [Test]
    public void The_json_files_of_the_engine_services_read_a_tag() {
        using var host = new EngineTestApp(RunEngineTests.EngineModules()).Build();

        var files = host.Services.GetRequiredService<JsonFiles>();

        Assert.That(files.Read<Umpire.Architecture.ITag>("\"kind:class\""), Is.EqualTo(TypeTag.Kind.Class));
    }
}
