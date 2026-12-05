using Tests.Shared;

// No namespace: NUnit runs this fixture one time around all the tests of the assembly.
// The tests run the engine in process on blocks of the repository, which writes their State/Stamps/ files (#508).
[SetUpFixture]
public sealed class KeptStampsFixture {
    KeptStamps? stamps;

    [OneTimeSetUp]
    public void Keep() => stamps = KeptStamps.InRepo();

    [OneTimeTearDown]
    public void Restore() => stamps?.Dispose();
}
