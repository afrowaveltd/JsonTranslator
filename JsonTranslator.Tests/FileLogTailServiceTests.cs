using JsonTranslator.Services;
using Microsoft.Extensions.Hosting;
using NSubstitute;

namespace JsonTranslator.Tests;

public sealed class FileLogTailServiceTests : IDisposable
{
    private readonly string _tempDirectory = Path.Combine(Path.GetTempPath(), $"jsontranslator-logs-{Guid.NewGuid():N}");

    [Fact]
    public async Task ReadRecentLinesAsync_ReturnsTailOfLatestLogFile()
    {
        string logDirectory = Path.Combine(_tempDirectory, "Log");
        Directory.CreateDirectory(logDirectory);
        string oldFile = Path.Combine(logDirectory, "old.txt");
        string newFile = Path.Combine(logDirectory, "new.txt");
        await File.WriteAllLinesAsync(oldFile, ["old-1", "old-2"]);
        await File.WriteAllLinesAsync(newFile, ["line-1", "line-2", "line-3"]);
        File.SetLastWriteTimeUtc(oldFile, DateTime.UtcNow.AddMinutes(-10));
        File.SetLastWriteTimeUtc(newFile, DateTime.UtcNow);

        IHostEnvironment hostEnvironment = Substitute.For<IHostEnvironment>();
        hostEnvironment.ContentRootPath.Returns(_tempDirectory);
        FileLogTailService service = new(hostEnvironment);

        IReadOnlyList<string> lines = await service.ReadRecentLinesAsync(2);

        Assert.Equal(["line-2", "line-3"], lines);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDirectory))
        {
            Directory.Delete(_tempDirectory, recursive: true);
        }
    }
}
