namespace CheckModel.Tests;

using Microsoft.CodeAnalysis.CSharp;
using Umpire.Architecture;
using Umpire.CheckModel;
using UmpireEngine;

[Parallelizable(ParallelScope.Self)]
public sealed class RowTests {
    const string Shape = """
        namespace Sample;

        public interface IShape;

        public class Base;

        public class Pen;

        [System.Obsolete]
        public partial class Circle : Base, IShape {
            public int Count;
            public Pen Make() { var link = new System.Uri("a"); return new Pen(); }
        }
        """;

    const string Members = """
        namespace Sample;

        public class Owner : System.IComparable, System.IDisposable {
            int System.IComparable.CompareTo(object? other) => 0;
            public void Dispose() { }
            protected System.Uri? Link;
            public void Change(ref int count) { }
        }
        """;

    [Test]
    public void A_compiler_made_type_gives_no_row_and_no_rows_of_its_chain() {
        using var build = new SampleBuild();
        build.Write("Ui/User.cs", "namespace Sample;\nfile sealed class Hidden : System.ArgumentException;\npublic class User { internal object Value = new Hidden(); }\n");

        var refs = new CompileFacts(build.Compile("Sample", "Ui/User.cs"), build.Block).Full().Types.Select(t => t.Ref.FullName).ToList();

        Assert.Multiple(() => {
            Assert.That(refs, Has.Member("Sample.User"));
            Assert.That(refs, Has.None.Contains("<"));
            Assert.That(refs, Has.No.Member("System.ArgumentException"));
        });
    }

    [Test]
    public void A_partial_type_in_two_files_has_the_paths_the_attributes_and_the_members_of_each_file() {
        using var build = new SampleBuild();
        build.Write("Ui/A.cs", "namespace Sample;\npublic partial class Part { public int First; }\n");
        build.Write("Ui/B.cs", "namespace Sample;\n[System.Obsolete]\npublic partial class Part { public System.Uri Second() => null!; }\n");

        var part = new CompileFacts(build.Compile("Sample", "Ui/A.cs", "Ui/B.cs"), build.Block).Full().Local.Single(t => t.Ref.FullName == "Sample.Part");

        Assert.Multiple(() => {
            Assert.That(part.Paths, Is.EqualTo(new[] { "Ui/A.cs", "Ui/B.cs" }));
            Assert.That(Targets(part, RelationKind.Attribute), Is.EqualTo(new[] { "System.ObsoleteAttribute" }));
            Assert.That(Exposed(part, "First"), Is.EqualTo(new[] { "System.Int32" }));
            Assert.That(Exposed(part, "Second()"), Is.EqualTo(new[] { "System.Uri" }));
        });
    }

    [Test]
    public void The_library_rows_keep_the_bases_and_the_attributes_and_the_paths_of_generated_files() {
        using var build = new SampleBuild();
        build.Write("Ui/Shape.cs", Shape);
        var compilation = build.Compile("Sample", "Ui/Shape.cs")
            .AddSyntaxTrees(CSharpSyntaxTree.ParseText("namespace Sample;\npartial class Circle;\n", path: "Generator/Assembly/Hint.g.cs"));
        var facts = new CompileFacts(compilation, build.Block, build.Block);

        var library = facts.Library(build.Block, path => "/_/" + BlockPath.Of(build.Block, path)).Local.Single(t => t.Ref.FullName == "Sample.Circle");
        var full = facts.Full().Local.Single(t => t.Ref.FullName == "Sample.Circle");

        Assert.Multiple(() => {
            Assert.That(Targets(library, RelationKind.Base), Is.EqualTo(new[] { "Sample.Base" }));
            Assert.That(Targets(library, RelationKind.Implements), Is.EqualTo(new[] { "Sample.IShape" }));
            Assert.That(Targets(library, RelationKind.Attribute), Is.EqualTo(new[] { "System.ObsoleteAttribute" }));
            Assert.That(Targets(library, RelationKind.Expose), Is.Empty);
            Assert.That(Targets(library, RelationKind.Use), Is.Empty);
            Assert.That(library.Tags.Has<TypeTag.Mutable>(), Is.False);
            Assert.That(library.Paths, Is.EqualTo(new[] { "/_/Hint.g.cs", "/_/Ui/Shape.cs" }));
            Assert.That(Targets(full, RelationKind.Use), Has.Member("System.Uri"));
            Assert.That(full.Tags.Has<TypeTag.Mutable>(), Is.True);
            Assert.That(full.Paths, Is.EqualTo(new[] { "Ui/Shape.cs" }));
        });
    }

    [Test]
    public void An_implementation_of_an_outside_interface_exposes_nothing() {
        var owner = Row(Members, "Sample.Owner");

        Assert.That(owner.Relations.Select(r => r.Member).OfType<string>(), Has.None.Contains("CompareTo").And.None.Contains("Dispose"));
    }

    [Test]
    public void A_protected_member_exposes_its_type_as_public() =>
        Assert.That(Row(Members, "Sample.Owner").Relations.Single(r => r.Member == "Link").Access, Is.EqualTo(Access.Public));

    [Test]
    public void A_ref_parameter_has_an_ampersand_in_the_member_text() =>
        Assert.That(Exposed(Row(Members, "Sample.Owner"), "Change(Int32&)"), Has.Member("System.Int32"));

    static FactsEntry Row(string source, string name) {
        using var build = new SampleBuild();
        build.Write("Ui/All.cs", source);
        return new CompileFacts(build.Compile("Sample", "Ui/All.cs"), build.Block).Full().Local.Single(t => t.Ref.FullName == name);
    }

    static IEnumerable<string> Targets(FactsEntry row, RelationKind kind) =>
        row.Relations.Where(r => r.Kind == kind).Select(r => r.Target.FullName);

    static IEnumerable<string> Exposed(FactsEntry row, string member) =>
        row.Relations.Where(r => r.Kind == RelationKind.Expose && r.Member == member).Select(r => r.Target.FullName);
}
