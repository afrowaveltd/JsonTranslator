namespace JsonTranslator.Services;

/// <summary>
/// Defines reading of recent application log entries.
/// </summary>
public interface ILogTailService
{
    /// <summary>
    /// Reads the most recent log lines from the latest log file.
    /// </summary>
    /// <param name="maxLines">The maximum number of lines to return.</param>
    /// <param name="cancellationToken">A token used to cancel the operation.</param>
    /// <returns>The recent log lines.</returns>
    Task<IReadOnlyList<string>> ReadRecentLinesAsync(int maxLines, CancellationToken cancellationToken = default);
}
