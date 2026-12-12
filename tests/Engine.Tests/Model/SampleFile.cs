namespace CheckModel.Tests;

sealed record SampleFile(string Path, bool IsGenerated, IReadOnlyList<SampleType> Types);
