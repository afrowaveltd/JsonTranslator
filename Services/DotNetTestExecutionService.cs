using System.Diagnostics;
using JsonTranslator.Models;
using Microsoft.Extensions.Hosting;

namespace JsonTranslator.Services;

/// <summary>
/// Runs <c>dotnet test</c> and streams progress updates for the TUI.
/// </summary>
public sealed class DotNetTestExecutionService : ITestExecutionService
{
    private readonly string _contentRootPath;
    private readonly ITestReportParser _reportParser;
    private readonly ILogger<DotNetTestExecutionService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="DotNetTestExecutionService"/> class.
    /// </summary>
    /// <param name="hostEnvironment">The host environment.</param>
    /// <param name="reportParser">The TRX report parser.</param>
    /// <param name="logger">The logger.</param>
    public DotNetTestExecutionService(IHostEnvironment hostEnvironment, ITestReportParser reportParser, ILogger<DotNetTestExecutionService> logger)
    {
        _contentRootPath = hostEnvironment.ContentRootPath;
        _reportParser = reportParser;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<TestRunSummary> RunAsync(IProgress<TestRunProgress>? progress = null, CancellationToken cancellationToken = default)
    {
        string projectPath = ResolveTestProjectPath();
        string resultsDirectory = Path.Combine(_contentRootPath, "TestResults", $"tui-{DateTime.UtcNow:yyyyMMddHHmmss}");
        string reportPath = Path.Combine(resultsDirectory, "tui-tests.trx");
        Directory.CreateDirectory(resultsDirectory);

        Queue<string> recentOutput = new();
        Stopwatch stopwatch = Stopwatch.StartNew();
        ReportProgress(progress, recentOutput, "Spouštím dotnet test...", stopwatch.Elapsed);

        ProcessStartInfo startInfo = new("dotnet")
        {
            WorkingDirectory = _contentRootPath,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            Arguments = $"test \"{projectPath}\" --nologo --logger \"trx;LogFileName=tui-tests.trx\" --results-directory \"{resultsDirectory}\"",
        };

        using Process process = new() { StartInfo = startInfo };
        process.Start();

        Task stdoutTask = PumpAsync(process.StandardOutput, recentOutput, progress, stopwatch, cancellationToken);
        Task stderrTask = PumpAsync(process.StandardError, recentOutput, progress, stopwatch, cancellationToken);

        await process.WaitForExitAsync(cancellationToken);
        await Task.WhenAll(stdoutTask, stderrTask);
        stopwatch.Stop();

        TestRunSummary summary = File.Exists(reportPath)
            ? _reportParser.Parse(reportPath)
            : new TestRunSummary
            {
                Status = process.ExitCode == 0 ? TestRunStatus.Succeeded : TestRunStatus.Failed,
                Message = process.ExitCode == 0 ? "Test run completed." : "Test run failed before a TRX report was produced.",
            };

        summary.ProjectPath = projectPath;
        summary.Duration = summary.Duration == TimeSpan.Zero ? stopwatch.Elapsed : summary.Duration;
        summary.RecentOutput = recentOutput.ToArray();
        if (string.IsNullOrWhiteSpace(summary.Message))
        {
            summary.Message = summary.Status == TestRunStatus.Succeeded ? "Testy proběhly úspěšně." : "Testy skončily chybou.";
        }

        ReportProgress(progress, recentOutput, summary.Message, stopwatch.Elapsed, summary.Status);
        return summary;
    }

    private async Task PumpAsync(
        StreamReader reader,
        Queue<string> recentOutput,
        IProgress<TestRunProgress>? progress,
        Stopwatch stopwatch,
        CancellationToken cancellationToken)
    {
        while (!reader.EndOfStream && !cancellationToken.IsCancellationRequested)
        {
            string? line = await reader.ReadLineAsync(cancellationToken);
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            EnqueueLine(recentOutput, line.Trim());
            ReportProgress(progress, recentOutput, line.Trim(), stopwatch.Elapsed);
        }
    }

    private static void ReportProgress(
        IProgress<TestRunProgress>? progress,
        Queue<string> recentOutput,
        string stage,
        TimeSpan elapsed,
        TestRunStatus status = TestRunStatus.Running)
    {
        progress?.Report(new TestRunProgress
        {
            Status = status,
            Stage = stage,
            Elapsed = elapsed,
            RecentOutput = recentOutput.ToArray(),
        });
    }

    private static void EnqueueLine(Queue<string> recentOutput, string line)
    {
        recentOutput.Enqueue(line);
        while (recentOutput.Count > 12)
        {
            recentOutput.Dequeue();
        }
    }

    private string ResolveTestProjectPath()
    {
        string exactPath = Path.Combine(_contentRootPath, "JsonTranslator.Tests", "JsonTranslator.Tests.csproj");
        if (File.Exists(exactPath))
        {
            return exactPath;
        }

        string? fallback = Directory
            .GetFiles(_contentRootPath, "*.Tests.csproj", SearchOption.AllDirectories)
            .FirstOrDefault();

        return fallback ?? throw new FileNotFoundException("No test project was found for TUI test execution.", exactPath);
    }
}
