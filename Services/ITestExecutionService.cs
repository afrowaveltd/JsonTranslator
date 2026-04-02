using JsonTranslator.Models;

namespace JsonTranslator.Services;

/// <summary>
/// Defines execution and live monitoring of automated tests.
/// </summary>
public interface ITestExecutionService
{
    /// <summary>
    /// Runs the test suite and reports live progress.
    /// </summary>
    /// <param name="progress">The optional progress sink for live updates.</param>
    /// <param name="cancellationToken">A token used to cancel the operation.</param>
    /// <returns>The final summary of the test run.</returns>
    Task<TestRunSummary> RunAsync(IProgress<TestRunProgress>? progress = null, CancellationToken cancellationToken = default);
}
