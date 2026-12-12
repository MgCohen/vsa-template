namespace CheckModel.Tests;

using StateHelpers;
using Umpire.Architecture;
using Umpire.CheckModel;
using UmpireEngine;

[Parallelizable(ParallelScope.Self)]
public sealed class FactTests {
    const string Source = """
        namespace Sample;

        using System;
        using System.Collections.Generic;

        public interface IShape { void Draw(Pen pen); }

        public sealed class Pen;

        [Obsolete("old", false)]
        public sealed partial class Circle<T> : Base, IShape where T : class, IShape {
            public const int Sides = 0;
            internal List<Pen> Pens { get; private set; } = [];
            public void Draw(Pen pen) { }
            protected static T? First(ref int count, params T[] all) => null;
        }

        public abstract class Base : IEquatable<Pen> {
            public bool Equals(Pen? other) => false;
            public class Inner;
        }

        public record Note(Pen Pen);

        public enum Color { Red }

        public delegate void Painted(Color color);

        public class Taker : IComparable<Pen[]> {
            public int CompareTo(Pen[]? other) => 0;
        }

        public struct Money {
            public static implicit operator Money(int value) => default;
        }

        public class Bag : List<int> {
            public void Add(string text) { }
        }

        public static class Maker {
            public static Pen Make() => new Pen();

            public static IEnumerable<IShape> Shapes() => [];
        }

        public static class Uses {
            public static void Run() {
                var pen = Maker.Make();
                new Circle<IShape>().Draw(pen);
                Base.Inner inner = new();
                _ = typeof(Note);
                _ = nameof(Painted);
                _ = Color.Red;
                foreach (var shape in Maker.Shapes()) { }
                Money money = 3;
                var bag = new Bag { 1 };
                var arrays = new[] { Maker.Make() };
            }
        }
        """;

    [Test]
    public void The_row_has_the_tags_and_the_bases_of_a_type() {
        var circle = Row("Circle`1");

        Assert.Multiple(() => {
            Assert.That(circle.Ref, Is.EqualTo(new TypeRef("Sample.Circle`1", "Sample")));
            Assert.That(circle.Tags.Has(new TypeTag.Sealed()) && circle.Tags.Has(new TypeTag.Partial()), Is.True);
            Assert.That(Targets(circle, RelationKind.Base), Is.EqualTo(new[] { "Sample.Base" }));
            Assert.That(Targets(circle, RelationKind.Implements), Is.EquivalentTo(new[] { "Sample.IShape", "System.IEquatable`1" }));
            Assert.That(Relation(circle, RelationKind.Implements, "System.IEquatable`1").Args.Select(a => a.FullName),
                Is.EqualTo(new[] { "Sample.Pen" }));
            Assert.That(Targets(circle, RelationKind.Attribute), Is.EqualTo(new[] { "System.ObsoleteAttribute" }));
        });
    }

    [Test]
    public void The_row_has_the_types_that_each_member_exposes() {
        var circle = Row("Circle`1");

        Assert.Multiple(() => {
            Assert.That(Exposed(circle, "Pens"), Is.EquivalentTo(new[] { "System.Collections.Generic.List`1", "Sample.Pen" }));
            Assert.That(circle.Relations.Where(r => r.Member == "Pens").Select(r => r.Access), Is.All.EqualTo(Access.Internal));
            Assert.That(Exposed(circle, "Draw(Pen)"), Is.EquivalentTo(new[] { "System.Void", "Sample.Pen" }));
            Assert.That(Exposed(circle, "Sides"), Is.EqualTo(new[] { "System.Int32" }));
        });
    }

    [TestCase("Circle`1", "Class")]
    [TestCase("IShape", "Interface")]
    [TestCase("Color", "Enum")]
    [TestCase("Painted", "Delegate")]
    [TestCase("Note", "Class")]
    [TestCase("Money", "Struct")]
    public void The_row_has_the_kind_of_a_type(string name, string kind) =>
        Assert.That(Row(name).Tags.Find<TypeTag.Kind>()?.ToString(), Does.Contain(kind));

    [TestCase("Sample.Pen")]
    [TestCase("Sample.Circle`1")]
    [TestCase("Sample.IShape")]
    [TestCase("Sample.Base+Inner")]
    [TestCase("Sample.Money")]
    [TestCase("System.Collections.Generic.List`1")]
    [TestCase("Sample.Note")]
    [TestCase("Sample.Painted")]
    [TestCase("Sample.Color")]
    [TestCase("Sample.Bag")]
    public void The_row_has_a_use_of_each_type_that_a_body_uses(string target) =>
        Assert.That(Targets(Row("Uses"), RelationKind.Use), Has.Member(target));

    [Test]
    public void A_type_that_a_member_exposes_and_a_body_uses_has_no_use() {
        var maker = Row("Maker");

        Assert.Multiple(() => {
            Assert.That(Targets(maker, RelationKind.Expose), Has.Member("Sample.Pen"));
            Assert.That(Targets(maker, RelationKind.Use), Has.No.Member("Sample.Pen"));
        });
    }

    [Test]
    public void A_base_argument_of_an_array_is_its_element_type() =>
        Assert.That(Relation(Row("Taker"), RelationKind.Implements, "System.IComparable`1").Args.Select(a => a.FullName),
            Is.EqualTo(new[] { "Sample.Pen" }));

    [TestCase("class S { const int A = 1; static readonly int B = 1; readonly int c; int D { get; init; } int E => 1; }", "")]
    [TestCase("class S { int a; static int b; int C { get; set; } int D { get; private set; } int this[int i] { set { } } }", "a,b,C,D,Item")]
    [TestCase("class S { event System.Action E; event System.Action F { add { } remove { } } }", "E")]
    [TestCase("record S(int P);", "")]
    [TestCase("record struct S(int P);", "P")]
    [TestCase("readonly record struct S(int P);", "")]
    [TestCase("interface S { int P { get; set; } }", "P")]
    [TestCase("enum S { A }", "")]
    [TestCase("class S(int p) { int P => p; }", "")]
    [TestCase("class S { int P { get; } = 1; }", "")]
    public void The_row_has_the_mutable_members(string type, string members) {
        using var build = new SampleBuild();
        build.Write("Ui/S.cs", $"namespace Sample;\npublic {type}\n");
        var facts = new CompileFacts(build.Compile("Sample", "Ui/S.cs"), build.Block).Full();
        var row = facts.Local.Single(t => t.Ref.FullName == "Sample.S");

        Assert.That(string.Join(",", row.Tags.Find<TypeTag.Mutable>()?.Members ?? []), Is.EqualTo(members));
    }

    [Test]
    public void A_qualifier_of_a_nested_type_is_not_a_use() =>
        Assert.That(Row("Uses").Relations.Select(r => r.Target.FullName), Has.No.Member("Sample.Base"));

    [Test]
    public void A_facts_file_is_the_same_text_after_a_read() {
        using var build = new SampleBuild();
        build.Write("Ui/All.cs", Source);
        var facts = new CompileFacts(build.Compile("Sample", "Ui/All.cs"), build.Block).Full();

        Assert.That(StateText.Write(FactsText.Read(StateText.Write(facts))), Is.EqualTo(StateText.Write(facts)));
    }

    static FactsEntry Row(string name) {
        using var build = new SampleBuild();
        build.Write("Ui/All.cs", Source);
        var facts = new CompileFacts(build.Compile("Sample", "Ui/All.cs"), build.Block).Full();
        return facts.Local.Single(t => t.Ref.FullName == "Sample." + name || t.Ref.FullName.EndsWith("+" + name, StringComparison.Ordinal));
    }

    static IEnumerable<string> Targets(FactsEntry row, RelationKind kind) =>
        row.Relations.Where(r => r.Kind == kind).Select(r => r.Target.FullName);

    static Relation Relation(FactsEntry row, RelationKind kind, string target) =>
        row.Relations.Single(r => r.Kind == kind && r.Target.FullName == target);

    static IEnumerable<string> Exposed(FactsEntry row, string member) =>
        row.Relations.Where(r => r.Kind == RelationKind.Expose && r.Member == member).Select(r => r.Target.FullName);
}
