using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using JsonTranslator.Helpers;
using JsonTranslator.Models;
using Microsoft.Extensions.Hosting;
using Spectre.Console;

namespace JsonTranslator.Services;

/// <summary>
/// Stores runtime service settings in a dedicated JSON file outside <c>appsettings.json</c>.
/// </summary>
public sealed class JsonServiceSettingsManager : IServiceSettingsManager
{
    private const string SettingsFileName = "service-settings.json";
    private readonly string _settingsFilePath;
    private readonly ILogger<JsonServiceSettingsManager> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="JsonServiceSettingsManager"/> class.
    /// </summary>
    /// <param name="hostEnvironment">The host environment.</param>
    /// <param name="logger">The logger.</param>
    public JsonServiceSettingsManager(IHostEnvironment hostEnvironment, ILogger<JsonServiceSettingsManager> logger)
    {
        _settingsFilePath = Path.Combine(hostEnvironment.ContentRootPath, SettingsFileName);
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<ServiceSettings> LoadAsync(CancellationToken cancellationToken = default)
    {
        if (!File.Exists(_settingsFilePath))
        {
            _logger.LogWarning("Runtime settings file {SettingsFilePath} was not found.", _settingsFilePath);
            return new ServiceSettings();
        }

        await using FileStream stream = File.OpenRead(_settingsFilePath);
        ServiceSettingsDocument? document = await JsonSerializer.DeserializeAsync<ServiceSettingsDocument>(stream, TranslationJson.Default, cancellationToken);
        return document?.ServiceSettings ?? new ServiceSettings();
    }

    /// <inheritdoc />
    public async Task SaveAsync(ServiceSettings settings, CancellationToken cancellationToken = default)
    {
        Validate(settings);
        Directory.CreateDirectory(Path.GetDirectoryName(_settingsFilePath)!);

        ServiceSettingsDocument document = new()
        {
            ServiceSettings = settings,
        };

        await using FileStream stream = File.Create(_settingsFilePath);
        await JsonSerializer.SerializeAsync(stream, document, TranslationJson.Default, cancellationToken);
        _logger.LogInformation("Runtime settings were written to {SettingsFilePath}.", _settingsFilePath);
    }

    /// <inheritdoc />
    public async Task ConfigureInteractivelyAsync(CancellationToken cancellationToken = default)
    {
        ServiceSettings current = await LoadAsync(cancellationToken);

        AnsiConsole.Write(new Rule("[yellow]Konfigurace runtime nastavení[/]"));
        AnsiConsole.MarkupLine($"Nastavení budou uložena do [green]{Markup.Escape(_settingsFilePath)}[/].");

        string defaultLanguage = PromptRequiredString("Výchozí jazyk", current.DefaultLanguage);
        string[] ignoreLanguages = PromptList("Ignorované jazyky", current.IgnoreLanguages);
        TimeSpan pollInterval = TimeSpan.FromMinutes(PromptInt("Interval spuštění v minutách", (int)Math.Max(1, current.PollInterval.TotalMinutes), minimum: 1));
        int preferredAlternatives = PromptInt("Počet alternativ LibreTranslate", current.PreferredAlternatives);
        Servers[] servers = PromptServers(current.Servers);
        string[] folders = PromptList("Lokální složky", current.Folders);
        FTP[] ftps = PromptFtps(current.FTPs);

        ServiceSettings updated = new()
        {
            DefaultLanguage = defaultLanguage,
            IgnoreLanguages = ignoreLanguages,
            PollInterval = pollInterval,
            PreferredAlternatives = preferredAlternatives,
            Servers = servers,
            Folders = folders,
            FTPs = ftps,
        };

        await SaveAsync(updated, cancellationToken);
        AnsiConsole.MarkupLine($"[green]Nastavení byla uložena do '{Markup.Escape(_settingsFilePath)}'.[/]");
    }

    private static void Validate(ServiceSettings settings)
    {
        ValidationContext context = new(settings);
        Validator.ValidateObject(settings, context, validateAllProperties: true);
    }

    private static string PromptRequiredString(string label, string currentValue)
    {
        while (true)
        {
            string value = PromptString(label, currentValue, secret: false);
            if (!string.IsNullOrWhiteSpace(value))
            {
                return value;
            }

            AnsiConsole.MarkupLine("[red]Hodnota je povinná.[/]");
        }
    }

    private static string PromptString(string label, string currentValue, bool secret)
    {
        TextPrompt<string> prompt = new($"{label} [[{Markup.Escape(currentValue)}]]");
        prompt.AllowEmpty();

        if (secret)
        {
            prompt.Secret();
        }

        string value = AnsiConsole.Prompt(prompt);
        return string.IsNullOrWhiteSpace(value) ? currentValue : value.Trim();
    }

    private static int PromptInt(string label, int currentValue, int minimum = 0)
    {
        TextPrompt<int> prompt = new TextPrompt<int>($"{label} [[{currentValue}]]")
            .DefaultValue(currentValue)
            .Validate(value => value >= minimum
                ? Spectre.Console.ValidationResult.Success()
                : Spectre.Console.ValidationResult.Error($"Zadej číslo větší nebo rovno {minimum}."));

        return AnsiConsole.Prompt(prompt);
    }

    private static string[] PromptList(string label, IReadOnlyCollection<string> currentValues)
    {
        string currentValue = string.Join(",", currentValues);
        string rawValue = PromptString(label, currentValue, secret: false);
        return rawValue
            .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private static Servers[] PromptServers(IReadOnlyList<Servers> currentServers)
    {
        int count = PromptInt("Počet překladových serverů", currentServers.Count, minimum: 1);
        List<Servers> result = [];

        for (int index = 0; index < count; index++)
        {
            Servers current = index < currentServers.Count ? currentServers[index] : new Servers();
            AnsiConsole.Write(new Rule($"[blue]Server #{index + 1}[/]"));

            bool useKey = string.Equals(PromptString("Použít API klíč? (true/false)", current.UseKey.ToString(), secret: false), "true", StringComparison.OrdinalIgnoreCase);
            result.Add(new Servers
            {
                Address = PromptRequiredString("Adresa serveru", current.Address),
                UseKey = useKey,
                Key = useKey ? PromptString("API klíč", current.Key, secret: false) : string.Empty,
            });
        }

        return [.. result];
    }

    private static FTP[] PromptFtps(IReadOnlyList<FTP> currentFtps)
    {
        int count = PromptInt("Počet FTP zdrojů", currentFtps.Count);
        List<FTP> result = [];

        for (int index = 0; index < count; index++)
        {
            FTP current = index < currentFtps.Count ? currentFtps[index] : new FTP();
            AnsiConsole.Write(new Rule($"[blue]FTP #{index + 1}[/]"));

            result.Add(new FTP
            {
                Server = PromptRequiredString("FTP server", current.Server),
                Login = PromptString("FTP login", current.Login, secret: false),
                Password = PromptString("FTP heslo", current.Password, secret: true),
                Folder = [.. PromptList("FTP složky", current.Folder)],
            });
        }

        return [.. result];
    }

    private sealed class ServiceSettingsDocument
    {
        public ServiceSettings ServiceSettings { get; set; } = new();
    }
}
