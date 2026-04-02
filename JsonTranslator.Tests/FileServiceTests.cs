using JsonTranslator.Services;
using Microsoft.Extensions.Logging;
using NSubstitute;

namespace JsonTranslator.Tests;

public sealed class FileServiceTests : IDisposable
{
    private readonly string _tempDirectory = Path.Combine(Path.GetTempPath(), $"jsontranslator-tests-{Guid.NewGuid():N}");

    [Fact]
    public async Task GetLanguageAsync_ReturnsEmptyDictionary_WhenFileDoesNotExist()
    {
        FileService service = new(Substitute.For<ILogger<FileService>>());

        Dictionary<string, string> result = await service.GetLanguageAsync(_tempDirectory, "cs");

        Assert.Empty(result);
    }

    [Fact]
    public async Task StoreLanguageAsync_PersistsDictionaryThatCanBeReadBack()
    {
        Directory.CreateDirectory(_tempDirectory);
        FileService service = new(Substitute.For<ILogger<FileService>>());
        Dictionary<string, string> expected = new(StringComparer.Ordinal)
        {
            ["hello"] = "Ahoj",
            ["bye"] = "Čau",
        };

        await service.StoreLanguageAsync(_tempDirectory, "cs", expected);
        Dictionary<string, string> result = await service.GetLanguageAsync(_tempDirectory, "cs");

        Assert.Equal(expected, result);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDirectory))
        {
            Directory.Delete(_tempDirectory, recursive: true);
        }
    }
}
