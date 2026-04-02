using JsonTranslator.Models;

namespace JsonTranslator.Services;

/// <summary>
/// Defines parsing of persisted test report files.
/// </summary>
public interface ITestReportParser
{
    /// <summary>
    /// Parses a test report file into a summary.
    /// </summary>
    /// <param name="reportPath">The path to the report file.</param>
    /// <returns>The parsed summary.</returns>
    TestRunSummary Parse(string reportPath);
}
