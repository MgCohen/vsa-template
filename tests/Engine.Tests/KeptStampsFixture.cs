using Tests.Shared;

// No namespace: NUnit runs this fixture one time around all the tests of the assembly.
// The tests run the engine in process on blocks of the repository, which writes their State/Stamps/ files (#508).
[SetUpFixture]
public sealed class KeptStampsFixture {
    KeptStamps? stamps;

    // Another test process can use the files of Notes at the same time (docs/testing.md, FixtureLock).
    [OneTimeSetUp]
    public void Keep() {
        using var notes = FixtureLock.Take("Notes");
        stamps = KeptStamps.InRepo();
    }

    [OneTimeTearDown]
    public void Restore() {
        using var notes = FixtureLock.Take("Notes");
        stamps?.Dispose();
    }
}
