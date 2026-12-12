namespace CheckModel.Tests;

using Umpire.CheckModel;

[Parallelizable(ParallelScope.Self)]
public sealed class MemberTextTests {
    [TestCase("Name", "Name")]
    [TestCase("Of(System.String)", "Of(String)")]
    [TestCase(".ctor(System.Int32,Umpire.CheckModel.TypeShape)", ".ctor(Int32,TypeShape)")]
    [TestCase("Read(System.Nullable`1<System.Int32>,System.String&)", "Read(Nullable`1<Int32>,String&)")]
    [TestCase(
        "Get(System.Collections.Generic.IReadOnlyList`1<Sample.Outer+Inner>,System.String[])",
        "Get(IReadOnlyList`1<Outer+Inner>,String[])")]
    [TestCase(
        "Umpire.Architecture.IPartChain.OfType(System.Nullable`1<System.Boolean>)",
        "IPartChain.OfType(Nullable`1<Boolean>)")]
    [TestCase("Umpire.Messages.Contracts.IMessageResult.Value", "IMessageResult.Value")]
    [TestCase(
        "System.Collections.Generic.IEnumerable<System.String>.GetEnumerator()",
        "IEnumerable<System.String>.GetEnumerator()")]
    public void A_member_text_has_no_namespace_and_keeps_two_name_parts(string text, string expected) =>
        Assert.That(MemberText.Of(text), Is.EqualTo(expected));

    [TestCase("Umpire.Architecture.IPartChain.OfType(System.Nullable`1<System.Boolean>)")]
    [TestCase(".ctor(System.Int32)")]
    public void A_short_member_text_does_not_change_again(string text) =>
        Assert.That(MemberText.Of(MemberText.Of(text)), Is.EqualTo(MemberText.Of(text)));
}
