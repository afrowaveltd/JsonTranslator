using JsonTranslator.Models;

namespace JsonTranslator.Services;

/// <summary>
/// Defines the interactive text-mode shell for the application.
/// </summary>
public interface ITextModeApplication
{
    /// <summary>
    /// Runs the text-mode menu until the user chooses to exit or start the worker.
    /// </summary>
    /// <param name="cancellationToken">A token used to cancel the operation.</param>
    /// <returns>The command selected by the user.</returns>
    Task<TextModeCommand> RunAsync(CancellationToken cancellationToken = default);
}
