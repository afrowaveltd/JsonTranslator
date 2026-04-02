using Microsoft.Extensions.Hosting;

namespace JsonTranslator.Services;

/// <summary>
/// Reads recent lines from the latest log file in the application log directory.
/// </summary>
public sealed class FileLogTailService : ILogTailService
{
    private readonly string _logDirectoryPath;

    /// <summary>
    /// Initializes a new instance of the <see cref="FileLogTailService"/> class.
    /// </summary>
    /// <param name="hostEnvironment">The host environment.</param>
    public FileLogTailService(IHostEnvironment hostEnvironment)
    {
        _logDirectoryPath = Path.Combine(hostEnvironment.ContentRootPath, "Log");
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<string>> ReadRecentLinesAsync(int maxLines, CancellationToken cancellationToken = default)
    {
        if (maxLines <= 0 || !Directory.Exists(_logDirectoryPath))
        {
            return [];
        }

        string? latestFile = Directory
            .EnumerateFiles(_logDirectoryPath, "*.txt", SearchOption.TopDirectoryOnly)
            .OrderByDescending(File.GetLastWriteTimeUtc)
            .FirstOrDefault();

        if (latestFile is null)
        {
            return [];
        }

        try
        {
            using FileStream stream = new(latestFile, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using StreamReader reader = new(stream);
            List<string> lines = [];

            while (!reader.EndOfStream)
            {
                string? line = await reader.ReadLineAsync(cancellationToken);
                if (string.IsNullOrWhiteSpace(line))
                {
                    continue;
                }

                string normalizedLine = Normalize(line);
                if (!IsUseful(normalizedLine))
                {
                    continue;
                }

                lines.Add(normalizedLine);
            }

            return lines.TakeLast(maxLines).ToArray();
        }
        catch
        {
            return [];
        }
    }

    private static bool IsUseful(string line)
        => !line.StartsWith("at ", StringComparison.Ordinal)
            && !line.StartsWith("System.", StringComparison.Ordinal)
            && !line.StartsWith("---", StringComparison.Ordinal);

    private static string Normalize(string line)
        => string.Join(' ', line.Split(' ', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
}
