namespace Umpire.CheckModel;

using Umpire.Vsa.Domain;

public sealed class StampRecord : Entity<string> {
    public StampRecord(string id, string value) {
        Id = id;
        Value = value;
    }

    public string Value { get; }
}
