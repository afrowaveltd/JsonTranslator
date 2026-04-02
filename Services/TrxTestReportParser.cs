using System.Xml.Linq;
using JsonTranslator.Models;

namespace JsonTranslator.Services;

/// <summary>
/// Parses Visual Studio TRX test reports.
/// </summary>
public sealed class TrxTestReportParser : ITestReportParser
{
    /// <inheritdoc />
    public TestRunSummary Parse(string reportPath)
    {
        XDocument document = XDocument.Load(reportPath);
        XElement root = document.Root ?? throw new InvalidOperationException("The TRX report does not contain a root element.");
        XNamespace ns = root.Name.Namespace;

        XElement counters = document.Descendants(ns + "Counters").FirstOrDefault()
            ?? throw new InvalidOperationException("The TRX report does not contain test counters.");
        XElement? resultSummary = document.Descendants(ns + "ResultSummary").FirstOrDefault();
        XElement? times = document.Descendants(ns + "Times").FirstOrDefault();

        DateTimeOffset? start = TryReadDateTimeOffset(times?.Attribute("start")?.Value);
        DateTimeOffset? finish = TryReadDateTimeOffset(times?.Attribute("finish")?.Value);

        return new TestRunSummary
        {
            Status = string.Equals(resultSummary?.Attribute("outcome")?.Value, "Passed", StringComparison.OrdinalIgnoreCase)
                ? TestRunStatus.Succeeded
                : TestRunStatus.Failed,
            Total = ParseInt(counters.Attribute("total")?.Value),
            Passed = ParseInt(counters.Attribute("passed")?.Value),
            Failed = ParseInt(counters.Attribute("failed")?.Value) + ParseInt(counters.Attribute("error")?.Value),
            Skipped = ParseInt(counters.Attribute("notExecuted")?.Value),
            Duration = start.HasValue && finish.HasValue ? finish.Value - start.Value : TimeSpan.Zero,
            Message = resultSummary?.Attribute("outcome")?.Value ?? string.Empty,
        };
    }

    private static int ParseInt(string? value)
        => int.TryParse(value, out int result) ? result : 0;

    private static DateTimeOffset? TryReadDateTimeOffset(string? value)
        => DateTimeOffset.TryParse(value, out DateTimeOffset result) ? result : null;
}
