using JsonTranslator.Models;
using JsonTranslator.Services;

namespace JsonTranslator.Tests;

public sealed class TrxTestReportParserTests : IDisposable
{
    private readonly string _tempFilePath = Path.Combine(Path.GetTempPath(), $"trx-parser-{Guid.NewGuid():N}.trx");

    [Fact]
    public void Parse_ReturnsSummaryFromTrxCounters()
    {
        File.WriteAllText(
            _tempFilePath,
            """
            <?xml version="1.0" encoding="utf-8"?>
            <TestRun xmlns="http://microsoft.com/schemas/VisualStudio/TeamTest/2010">
              <Times creation="2026-04-01T10:00:00.0000000+00:00" queuing="2026-04-01T10:00:00.0000000+00:00" start="2026-04-01T10:00:02.0000000+00:00" finish="2026-04-01T10:00:05.5000000+00:00" />
              <ResultSummary outcome="Passed">
                <Counters total="5" executed="5" passed="4" failed="1" error="0" timeout="0" aborted="0" inconclusive="0" passedButRunAborted="0" notRunnable="0" notExecuted="1" disconnected="0" warning="0" completed="5" inProgress="0" pending="0" />
              </ResultSummary>
            </TestRun>
            """);

        TrxTestReportParser parser = new();
        TestRunSummary summary = parser.Parse(_tempFilePath);

        Assert.Equal(TestRunStatus.Succeeded, summary.Status);
        Assert.Equal(5, summary.Total);
        Assert.Equal(4, summary.Passed);
        Assert.Equal(1, summary.Failed);
        Assert.Equal(1, summary.Skipped);
        Assert.Equal(TimeSpan.FromSeconds(3.5), summary.Duration);
    }

    public void Dispose()
    {
        if (File.Exists(_tempFilePath))
        {
            File.Delete(_tempFilePath);
        }
    }
}
