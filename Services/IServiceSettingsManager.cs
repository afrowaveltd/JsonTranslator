using JsonTranslator.Models;

namespace JsonTranslator.Services;

/// <summary>
/// Defines operations for loading, saving, and interactively configuring runtime service settings.
/// </summary>
public interface IServiceSettingsManager
{
    /// <summary>
    /// Loads the current runtime settings from the external JSON file.
    /// </summary>
    /// <param name="cancellationToken">A token used to cancel the operation.</param>
    /// <returns>The loaded settings or default settings when the file does not exist.</returns>
    Task<ServiceSettings> LoadAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Saves the provided runtime settings to the external JSON file.
    /// </summary>
    /// <param name="settings">The settings to persist.</param>
    /// <param name="cancellationToken">A token used to cancel the operation.</param>
    /// <returns>A task that completes when the file has been written.</returns>
    Task SaveAsync(ServiceSettings settings, CancellationToken cancellationToken = default);

    /// <summary>
    /// Runs an interactive console wizard that updates the runtime settings file.
    /// </summary>
    /// <param name="cancellationToken">A token used to cancel the operation.</param>
    /// <returns>A task that completes when the configuration flow finishes.</returns>
    Task ConfigureInteractivelyAsync(CancellationToken cancellationToken = default);
}
