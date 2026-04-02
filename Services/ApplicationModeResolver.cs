using JsonTranslator.Models;

namespace JsonTranslator.Services;

/// <summary>
/// Resolves the startup mode for the current process invocation.
/// </summary>
public static class ApplicationModeResolver
{
    /// <summary>
    /// Resolves the startup mode from command-line arguments and terminal capabilities.
    /// </summary>
    /// <param name="args">The command-line arguments.</param>
    /// <param name="isUserInteractive">A value indicating whether the process is running interactively.</param>
    /// <param name="isInputRedirected">A value indicating whether standard input is redirected.</param>
    /// <param name="isOutputRedirected">A value indicating whether standard output is redirected.</param>
    /// <returns>The resolved application mode.</returns>
    public static ApplicationMode Resolve(string[] args, bool isUserInteractive, bool isInputRedirected, bool isOutputRedirected)
    {
        if (args.Any(static argument => string.Equals(argument, "--configure", StringComparison.OrdinalIgnoreCase)))
        {
            return ApplicationMode.Configure;
        }

        if (args.Any(static argument => string.Equals(argument, "--worker", StringComparison.OrdinalIgnoreCase)))
        {
            return ApplicationMode.Worker;
        }

        if (args.Any(static argument => string.Equals(argument, "--text", StringComparison.OrdinalIgnoreCase)))
        {
            return ApplicationMode.Text;
        }

        return isUserInteractive && !isInputRedirected && !isOutputRedirected
            ? ApplicationMode.Text
            : ApplicationMode.Worker;
    }
}
