namespace SlotSpike.Outside;

using SlotSpike;

public sealed record Note(string Text);

public sealed record NoteSlot() : Slot<Note>(Order: 250);

public static class NoteSlotMethods {
    public static SentenceBuilder WithNotes(this SentenceBuilder builder) =>
        builder.WithSlot<NoteSlot, Note>((sentence, note) => sentence.Parts.Add($"({note.Text})"));

    public static SentenceBuilder Note(this SentenceBuilder builder, string text) =>
        builder.Add<NoteSlot, Note>(new Note(text));
}
