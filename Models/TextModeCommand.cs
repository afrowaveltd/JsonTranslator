namespace JsonTranslator.Models;

/// <summary>
/// Defines the actions that can be selected from the text mode menu.
/// </summary>
public enum TextModeCommand
{
    /// <summary>
    /// Closes the menu without starting the worker.
    /// </summary>
    Exit,

    /// <summary>
    /// Starts the worker host after leaving the menu.
    /// </summary>
    RunWorker,
}
