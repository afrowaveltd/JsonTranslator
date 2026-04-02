using System.Globalization;
using JsonTranslator.Models;
using Spectre.Console;

namespace JsonTranslator.Services;

/// <summary>
/// Provides an interactive text-mode shell using Spectre.Console.
/// </summary>
public sealed class TextModeApplication : ITextModeApplication
{
    private static readonly TimeSpan DashboardRefreshInterval = TimeSpan.FromSeconds(1);
    private readonly IServiceSettingsManager _settingsManager;
    private readonly ITranslationSynchronizationService _synchronizationService;
    private readonly ITestExecutionService _testExecutionService;
    private readonly ISynchronizationMonitor _synchronizationMonitor;
    private readonly ILogTailService _logTailService;
    private readonly ILogger<TextModeApplication> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="TextModeApplication"/> class.
    /// </summary>
    /// <param name="settingsManager">The runtime settings manager.</param>
    /// <param name="synchronizationService">The synchronization service.</param>
    /// <param name="testExecutionService">The test execution service.</param>
    /// <param name="synchronizationMonitor">The synchronization progress monitor.</param>
    /// <param name="logTailService">The application log reader.</param>
    /// <param name="logger">The logger.</param>
    public TextModeApplication(
        IServiceSettingsManager settingsManager,
        ITranslationSynchronizationService synchronizationService,
        ITestExecutionService testExecutionService,
        ISynchronizationMonitor synchronizationMonitor,
        ILogTailService logTailService,
        ILogger<TextModeApplication> logger)
    {
        _settingsManager = settingsManager;
        _synchronizationService = synchronizationService;
        _testExecutionService = testExecutionService;
        _synchronizationMonitor = synchronizationMonitor;
        _logTailService = logTailService;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<TextModeCommand> RunAsync(CancellationToken cancellationToken = default)
    {
        DashboardState state = new();
        await RefreshDashboardStateAsync(state, cancellationToken);
        AddActivity(state, "TUI byl spuštěn.");

        while (!cancellationToken.IsCancellationRequested)
        {
            await RefreshDashboardStateAsync(state, cancellationToken);
            RenderDashboard(state);

            ConsoleKeyInfo? keyInfo = await WaitForShortcutAsync(cancellationToken);
            if (!keyInfo.HasValue)
            {
                continue;
            }

            switch (keyInfo.Value.Key)
            {
                case ConsoleKey.W:
                    AddActivity(state, "Uživatel vybral spuštění workeru.");
                    return TextModeCommand.RunWorker;
                case ConsoleKey.S:
                    await RunSingleSynchronizationAsync(state, cancellationToken);
                    break;
                case ConsoleKey.T:
                    await RunTestsAsync(state, cancellationToken);
                    break;
                case ConsoleKey.R:
                    AddActivity(state, "Dashboard byl obnoven.");
                    break;
                case ConsoleKey.D:
                    await ShowSettingsDetailsAsync(state, cancellationToken);
                    break;
                case ConsoleKey.E:
                    await ManageSettingsAsync(state, cancellationToken);
                    break;
                case ConsoleKey.L:
                    await ShowLogsAsync(state, cancellationToken);
                    break;
                case ConsoleKey.Q:
                case ConsoleKey.Escape:
                    AddActivity(state, "TUI byl ukončen.");
                    return TextModeCommand.Exit;
            }
        }

        return TextModeCommand.Exit;
    }

    private async Task RunSingleSynchronizationAsync(DashboardState state, CancellationToken cancellationToken)
    {
        state.IsBusy = true;
        state.BusyOperation = "Synchronizace";
        AddActivity(state, "Spouštím jednorázovou synchronizaci.");

        try
        {
            await AnsiConsole.Live(BuildDashboard(state))
                .StartAsync(async context =>
                {
                    await _synchronizationService.RunCycleAsync(cancellationToken);
                    await RefreshDashboardStateAsync(state, cancellationToken);
                    AddActivity(state, "Synchronizace byla dokončena.");
                    state.IsBusy = false;
                    state.BusyOperation = string.Empty;
                    context.UpdateTarget(BuildDashboard(state));
                    context.Refresh();
                });
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Text mode synchronization failed.");
            await RefreshDashboardStateAsync(state, cancellationToken);
            state.IsBusy = false;
            state.BusyOperation = string.Empty;
            AddActivity(state, $"Synchronizace selhala: {exception.Message}");
        }
    }

    private async Task RunTestsAsync(DashboardState state, CancellationToken cancellationToken)
    {
        state.IsBusy = true;
        state.BusyOperation = "Testy";
        state.LiveTestProgress = new TestRunProgress
        {
            Status = TestRunStatus.Running,
            Stage = "Inicializuji spuštění testů...",
        };
        AddActivity(state, "Spouštím testy z TUI.");

        LiveDisplayContext? liveContext = null;
        Progress<TestRunProgress> progress = new(update =>
        {
            state.LiveTestProgress = update;
            if (!string.IsNullOrWhiteSpace(update.Stage))
            {
                AddActivity(state, update.Stage);
            }

            liveContext?.UpdateTarget(BuildDashboard(state));
            liveContext?.Refresh();
        });

        try
        {
            await AnsiConsole.Live(BuildDashboard(state))
                .StartAsync(async context =>
                {
                    liveContext = context;
                    TestRunSummary summary = await _testExecutionService.RunAsync(progress, cancellationToken);
                    state.LastTestSummary = summary;
                    state.LiveTestProgress = new TestRunProgress
                    {
                        Status = summary.Status,
                        Stage = summary.Message,
                        Elapsed = summary.Duration,
                        RecentOutput = summary.RecentOutput,
                    };
                    state.IsBusy = false;
                    state.BusyOperation = string.Empty;
                    AddActivity(state, summary.Message);
                    context.UpdateTarget(BuildDashboard(state));
                    context.Refresh();
                });
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "TUI test execution failed.");
            state.LiveTestProgress = new TestRunProgress
            {
                Status = TestRunStatus.Failed,
                Stage = exception.Message,
            };
            state.LastTestSummary = new TestRunSummary
            {
                Status = TestRunStatus.Failed,
                Message = exception.Message,
            };
            state.IsBusy = false;
            state.BusyOperation = string.Empty;
            AddActivity(state, $"Testy selhaly: {exception.Message}");
        }
    }

    private async Task ShowSettingsDetailsAsync(DashboardState state, CancellationToken cancellationToken)
    {
        await RefreshDashboardStateAsync(state, cancellationToken);
        AnsiConsole.Clear();
        AnsiConsole.Write(new Panel(CreateSettingsTable(state.Settings)).Header("Souhrn nastavení"));
        AnsiConsole.Write(CreateServersTable(state.Settings));
        AnsiConsole.Write(CreateFoldersTable(state.Settings));
        AnsiConsole.Write(CreateFtpsTable(state.Settings));
        WaitForAnyKey("Pokračuj stiskem libovolné klávesy...");
    }

    private async Task ShowLogsAsync(DashboardState state, CancellationToken cancellationToken)
    {
        await RefreshDashboardStateAsync(state, cancellationToken);
        AnsiConsole.Clear();
        AnsiConsole.Write(new Panel(CreateLogsTable(state)).Header("Poslední logy"));
        WaitForAnyKey("Pokračuj stiskem libovolné klávesy...");
    }

    private async Task ManageSettingsAsync(DashboardState state, CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            ServiceSettings settings = await _settingsManager.LoadAsync(cancellationToken);
            AnsiConsole.Clear();
            string choice = AnsiConsole.Prompt(
                new SelectionPrompt<string>()
                    .Title("[yellow]Správa nastavení[/]")
                    .AddChoices([
                        "Obecné nastavení",
                        "Servery",
                        "Lokální složky",
                        "FTP zdroje",
                        "Zpět",
                    ]));

            switch (choice)
            {
                case "Obecné nastavení":
                    await EditGeneralSettingsAsync(settings, cancellationToken);
                    break;
                case "Servery":
                    await ManageServersAsync(settings, cancellationToken);
                    break;
                case "Lokální složky":
                    await ManageFoldersAsync(settings, cancellationToken);
                    break;
                case "FTP zdroje":
                    await ManageFtpsAsync(settings, cancellationToken);
                    break;
                default:
                    await RefreshDashboardStateAsync(state, cancellationToken);
                    return;
            }
        }
    }

    private async Task EditGeneralSettingsAsync(ServiceSettings settings, CancellationToken cancellationToken)
    {
        settings.DefaultLanguage = PromptRequiredString("Výchozí jazyk", settings.DefaultLanguage);
        settings.IgnoreLanguages = PromptList("Ignorované jazyky", settings.IgnoreLanguages);
        settings.PollInterval = TimeSpan.FromMinutes(PromptInt("Interval synchronizace v minutách", (int)Math.Max(1, settings.PollInterval.TotalMinutes), minimum: 1));
        settings.PreferredAlternatives = PromptInt("Počet alternativ LibreTranslate", settings.PreferredAlternatives, minimum: 0);
        await _settingsManager.SaveAsync(settings, cancellationToken);
    }

    private async Task ManageServersAsync(ServiceSettings settings, CancellationToken cancellationToken)
    {
        List<Servers> servers = [.. settings.Servers];
        while (true)
        {
            AnsiConsole.Clear();
            AnsiConsole.Write(new Panel(CreateServersTable(new ServiceSettings { Servers = [.. servers] })).Header("Správa serverů"));
            List<string> choices = ["Přidat server", .. servers.Select((server, index) => $"Upravit server #{index + 1}: {server.Address}"), "Zpět"];
            string choice = AnsiConsole.Prompt(new SelectionPrompt<string>().Title("Vyber akci").AddChoices(choices));
            if (choice == "Zpět")
            {
                settings.Servers = [.. servers];
                await _settingsManager.SaveAsync(settings, cancellationToken);
                return;
            }

            if (choice == "Přidat server")
            {
                servers.Add(EditServer(new Servers()));
                continue;
            }

            int index = choices.IndexOf(choice) - 1;
            string action = AnsiConsole.Prompt(new SelectionPrompt<string>().Title("Akce").AddChoices(["Upravit", "Odstranit", "Zpět"]));
            if (action == "Upravit")
            {
                servers[index] = EditServer(servers[index]);
            }
            else if (action == "Odstranit")
            {
                servers.RemoveAt(index);
            }
        }
    }

    private async Task ManageFoldersAsync(ServiceSettings settings, CancellationToken cancellationToken)
    {
        List<string> folders = [.. settings.Folders];
        while (true)
        {
            AnsiConsole.Clear();
            AnsiConsole.Write(new Panel(CreateFoldersTable(new ServiceSettings { Folders = [.. folders] })).Header("Správa lokálních složek"));
            List<string> choices = ["Přidat složku", .. folders.Select((folder, index) => $"Upravit složku #{index + 1}: {folder}"), "Zpět"];
            string choice = AnsiConsole.Prompt(new SelectionPrompt<string>().Title("Vyber akci").AddChoices(choices));
            if (choice == "Zpět")
            {
                settings.Folders = [.. folders];
                await _settingsManager.SaveAsync(settings, cancellationToken);
                return;
            }

            if (choice == "Přidat složku")
            {
                folders.Add(PromptRequiredString("Cesta složky", string.Empty));
                continue;
            }

            int index = choices.IndexOf(choice) - 1;
            string action = AnsiConsole.Prompt(new SelectionPrompt<string>().Title("Akce").AddChoices(["Upravit", "Odstranit", "Zpět"]));
            if (action == "Upravit")
            {
                folders[index] = PromptRequiredString("Cesta složky", folders[index]);
            }
            else if (action == "Odstranit")
            {
                folders.RemoveAt(index);
            }
        }
    }

    private async Task ManageFtpsAsync(ServiceSettings settings, CancellationToken cancellationToken)
    {
        List<FTP> ftps = settings.FTPs.Select(CloneFtp).ToList();
        while (true)
        {
            AnsiConsole.Clear();
            AnsiConsole.Write(new Panel(CreateFtpsTable(new ServiceSettings { FTPs = [.. ftps] })).Header("Správa FTP zdrojů"));
            List<string> choices = ["Přidat FTP zdroj", .. ftps.Select((ftp, index) => $"Upravit FTP #{index + 1}: {ftp.Server}"), "Zpět"];
            string choice = AnsiConsole.Prompt(new SelectionPrompt<string>().Title("Vyber akci").AddChoices(choices));
            if (choice == "Zpět")
            {
                settings.FTPs = [.. ftps];
                await _settingsManager.SaveAsync(settings, cancellationToken);
                return;
            }

            if (choice == "Přidat FTP zdroj")
            {
                ftps.Add(EditFtp(new FTP()));
                continue;
            }

            int index = choices.IndexOf(choice) - 1;
            string action = AnsiConsole.Prompt(new SelectionPrompt<string>().Title("Akce").AddChoices(["Upravit", "Odstranit", "Zpět"]));
            if (action == "Upravit")
            {
                ftps[index] = EditFtp(ftps[index]);
            }
            else if (action == "Odstranit")
            {
                ftps.RemoveAt(index);
            }
        }
    }

    private static Servers EditServer(Servers current)
    {
        bool useKey = PromptBool("Použít API klíč", current.UseKey);
        return new Servers
        {
            Address = PromptRequiredString("Adresa serveru", current.Address),
            UseKey = useKey,
            Key = useKey ? PromptString("API klíč", current.Key, secret: false) : string.Empty,
        };
    }

    private static FTP EditFtp(FTP current)
        => new()
        {
            Server = PromptRequiredString("FTP server", current.Server),
            Login = PromptString("FTP login", current.Login, secret: false),
            Password = PromptString("FTP heslo", current.Password, secret: true),
            Folder = [.. PromptList("FTP složky", current.Folder)],
        };

    private async Task RefreshDashboardStateAsync(DashboardState state, CancellationToken cancellationToken)
    {
        state.Settings = await _settingsManager.LoadAsync(cancellationToken);
        state.LogLines = await _logTailService.ReadRecentLinesAsync(8, cancellationToken);
        state.Synchronization = _synchronizationMonitor.Current;
    }

    private async Task<ConsoleKeyInfo?> WaitForShortcutAsync(CancellationToken cancellationToken)
    {
        DateTimeOffset startedAt = DateTimeOffset.UtcNow;
        while (DateTimeOffset.UtcNow - startedAt < DashboardRefreshInterval)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (Console.KeyAvailable)
            {
                return Console.ReadKey(intercept: true);
            }

            await Task.Delay(100, cancellationToken);
        }

        return null;
    }

    private static void RenderDashboard(DashboardState state)
    {
        AnsiConsole.Clear();
        AnsiConsole.Write(BuildDashboard(state));
    }

    private static Layout BuildDashboard(DashboardState state)
    {
        int width = AnsiConsole.Profile.Width;
        Layout root = new("Root");
        root.SplitRows(
            new Layout("Header").Size(3),
            new Layout("Overview"),
            new Layout("Tests"),
            new Layout("Logs"),
            new Layout("Activity"),
            new Layout("Footer").Size(3));

        root["Header"].Update(CreateHeader(state));

        if (width >= 150)
        {
            root["Overview"].SplitColumns(
                new Layout("Settings").Ratio(2),
                new Layout("Sync").Ratio(2),
                new Layout("Shortcuts").Ratio(1));
        }
        else
        {
            root["Overview"].SplitRows(
                new Layout("Settings"),
                new Layout("Sync"),
                new Layout("Shortcuts"));
        }

        root["Settings"].Update(new Panel(CreateSettingsTable(state.Settings)).Header("Nastavení"));
        root["Sync"].Update(new Panel(CreateSynchronizationTable(state)).Header("Synchronizace"));
        root["Shortcuts"].Update(new Panel(new Markup(CreateShortcutsMarkup())).Header("Zkratky"));
        root["Tests"].Update(new Panel(CreateTestsTable(state)).Header("Testy"));
        root["Logs"].Update(new Panel(CreateLogsTable(state)).Header("Logy"));
        root["Activity"].Update(new Panel(CreateActivityTable(state)).Header("Poslední události"));
        root["Footer"].Update(new Panel(new Markup(CreateFooterMarkup(state))).Header("Stav"));

        return root;
    }

    private static Panel CreateHeader(DashboardState state)
    {
        string title = state.IsBusy
            ? $"[yellow]JsonTranslator TUI[/] • [blue]{Markup.Escape(state.BusyOperation)}[/]"
            : "[yellow]JsonTranslator TUI[/] • [green]Připraven[/]";
        return new Panel(new Markup(title)).Expand();
    }

    private static Table CreateSynchronizationTable(DashboardState state)
    {
        SynchronizationProgressSnapshot snapshot = state.Synchronization;
        Table table = CreateCompactTable();
        table.AddColumn("Položka");
        table.AddColumn("Hodnota");
        table.AddRow("Fáze", Markup.Escape(FormatSynchronizationStage(snapshot.Stage)));
        table.AddRow("Zpráva", Markup.Escape(TrimForDisplay(snapshot.Message, 70)));
        table.AddRow("Překlad", Markup.Escape(CreateProgressBar(snapshot.ProcessedToAdd, snapshot.TotalToAdd)));
        table.AddRow("Uložení", Markup.Escape(CreateProgressBar(snapshot.ProcessedStores, snapshot.TotalStores)));
        table.AddRow("Mazání", snapshot.TotalToRemove.ToString(CultureInfo.InvariantCulture));
        table.AddRow("Start", Markup.Escape(snapshot.StartedAt?.ToString("g", CultureInfo.GetCultureInfo("cs-CZ")) ?? "-"));
        table.AddRow("Konec", Markup.Escape(snapshot.FinishedAt?.ToString("g", CultureInfo.GetCultureInfo("cs-CZ")) ?? "-"));
        return table;
    }

    private static Table CreateTestsTable(DashboardState state)
    {
        Table table = CreateCompactTable();
        table.AddColumn("Položka");
        table.AddColumn("Hodnota");

        TestRunSummary? summary = state.LastTestSummary;
        TestRunProgress progress = state.LiveTestProgress;
        table.AddRow("Stav", FormatTestStatus(summary?.Status ?? progress.Status));
        table.AddRow("Fáze", Markup.Escape(TrimForDisplay(progress.Stage, 90)));
        table.AddRow("Doba", Markup.Escape((summary?.Duration ?? progress.Elapsed).ToString()));
        table.AddRow("Celkem", (summary?.Total ?? 0).ToString(CultureInfo.InvariantCulture));
        table.AddRow("OK", (summary?.Passed ?? 0).ToString(CultureInfo.InvariantCulture));
        table.AddRow("Fail", (summary?.Failed ?? 0).ToString(CultureInfo.InvariantCulture));
        table.AddRow("Skip", (summary?.Skipped ?? 0).ToString(CultureInfo.InvariantCulture));
        table.AddRow("Projekt", Markup.Escape(TrimForDisplay(summary?.ProjectPath ?? string.Empty, 90)));
        if (progress.RecentOutput.Count > 0)
        {
            foreach ((string line, int index) in progress.RecentOutput.TakeLast(4).Select((line, index) => (line, index)))
            {
                table.AddRow($"Výstup {index + 1}", Markup.Escape(TrimForDisplay(line, 90)));
            }
        }

        return table;
    }

    private static Table CreateLogsTable(DashboardState state)
    {
        Table table = CreateCompactTable();
        table.AddColumn("Čas / řádek");
        table.AddColumn("Zpráva");
        if (state.LogLines.Count == 0)
        {
            table.AddRow("-", "Zatím bez logů.");
            return table;
        }

        foreach ((string line, int index) in state.LogLines.TakeLast(6).Select((line, index) => (line, index)))
        {
            table.AddRow((index + 1).ToString(CultureInfo.InvariantCulture), Markup.Escape(TrimForDisplay(line, 110)));
        }

        return table;
    }

    private static Table CreateActivityTable(DashboardState state)
    {
        Table table = CreateCompactTable();
        table.AddColumn("Čas");
        table.AddColumn("Událost");

        if (state.RecentActivity.Count == 0)
        {
            table.AddRow("-", "Zatím bez událostí.");
            return table;
        }

        foreach ((DateTimeOffset time, string message) in state.RecentActivity.TakeLast(6))
        {
            table.AddRow(time.ToString("T", CultureInfo.GetCultureInfo("cs-CZ")), Markup.Escape(TrimForDisplay(message, 90)));
        }

        return table;
    }

    private static Table CreateSettingsTable(ServiceSettings settings)
    {
        Table summaryTable = CreateCompactTable();
        summaryTable.AddColumn("Položka");
        summaryTable.AddColumn("Hodnota");
        summaryTable.AddRow("Výchozí jazyk", Markup.Escape(settings.DefaultLanguage));
        summaryTable.AddRow("Ignorované jazyky", Markup.Escape(string.Join(", ", settings.IgnoreLanguages)));
        summaryTable.AddRow("Interval", Markup.Escape(settings.PollInterval.ToString()));
        summaryTable.AddRow("Alternativy", settings.PreferredAlternatives.ToString(CultureInfo.InvariantCulture));
        summaryTable.AddRow("Servery", settings.Servers.Length.ToString(CultureInfo.InvariantCulture));
        summaryTable.AddRow("Složky", settings.Folders.Length.ToString(CultureInfo.InvariantCulture));
        summaryTable.AddRow("FTP", settings.FTPs.Length.ToString(CultureInfo.InvariantCulture));
        return summaryTable;
    }

    private static Table CreateServersTable(ServiceSettings settings)
    {
        Table table = CreateCompactTable();
        table.AddColumn("Adresa");
        table.AddColumn("API klíč");
        if (settings.Servers.Length == 0)
        {
            table.AddRow("-", "Žádný server");
            return table;
        }

        foreach (Servers server in settings.Servers)
        {
            table.AddRow(Markup.Escape(TrimForDisplay(server.Address, 90)), server.UseKey ? "Ano" : "Ne");
        }

        return table;
    }

    private static Table CreateFoldersTable(ServiceSettings settings)
    {
        Table table = CreateCompactTable();
        table.AddColumn("Cesta");
        if (settings.Folders.Length == 0)
        {
            table.AddRow("Žádná složka");
            return table;
        }

        foreach (string folder in settings.Folders)
        {
            table.AddRow(Markup.Escape(TrimForDisplay(folder, 100)));
        }

        return table;
    }

    private static Table CreateFtpsTable(ServiceSettings settings)
    {
        Table table = CreateCompactTable();
        table.AddColumn("Server");
        table.AddColumn("Složky");
        table.AddColumn("Login");
        if (settings.FTPs.Length == 0)
        {
            table.AddRow("-", "-", "Žádný FTP zdroj");
            return table;
        }

        foreach (FTP ftp in settings.FTPs)
        {
            table.AddRow(
                Markup.Escape(TrimForDisplay(ftp.Server, 40)),
                Markup.Escape(TrimForDisplay(string.Join(", ", ftp.Folder), 50)),
                Markup.Escape(TrimForDisplay(ftp.Login, 20)));
        }

        return table;
    }

    private static string CreateShortcutsMarkup()
        => "[yellow]W[/] worker\n[yellow]S[/] synchronizace\n[yellow]T[/] testy\n[yellow]R[/] refresh\n[yellow]D[/] detail\n[yellow]E[/] editace\n[yellow]L[/] logy\n[yellow]Q[/] konec";

    private static string CreateFooterMarkup(DashboardState state)
        => state.IsBusy
            ? $"[yellow]Probíhá operace:[/] {Markup.Escape(state.BusyOperation)}"
            : "[grey]Dashboard se obnovuje automaticky každou sekundu. Klávesa R vynutí okamžitý refresh.[/]";

    private static string FormatTestStatus(TestRunStatus status)
        => status switch
        {
            TestRunStatus.Succeeded => "[green]OK[/]",
            TestRunStatus.Failed => "[red]FAIL[/]",
            TestRunStatus.Running => "[yellow]RUN[/]",
            _ => "[grey]IDLE[/]",
        };

    private static string FormatSynchronizationStage(SynchronizationStage stage)
        => stage switch
        {
            SynchronizationStage.WaitingForServer => "Čekání na server",
            SynchronizationStage.RefreshingSources => "Obnova zdrojů",
            SynchronizationStage.LoadingTranslations => "Načítání překladů",
            SynchronizationStage.ComputingWorkload => "Výpočet změn",
            SynchronizationStage.Translating => "Překlad",
            SynchronizationStage.StoringResults => "Ukládání",
            SynchronizationStage.Completed => "Dokončeno",
            SynchronizationStage.Failed => "Selhalo",
            _ => "Nečinné",
        };

    private static string CreateProgressBar(int processed, int total)
    {
        if (total <= 0)
        {
            return "0/0";
        }

        const int width = 12;
        double ratio = Math.Clamp((double)processed / total, 0, 1);
        int filled = (int)Math.Round(ratio * width, MidpointRounding.AwayFromZero);
        return $"[{new string('#', filled)}{new string('-', width - filled)}] {processed}/{total}";
    }

    private static Table CreateCompactTable()
    {
        Table table = new();
        table.Border = TableBorder.Simple;
        table.Expand();
        return table;
    }

    private static string TrimForDisplay(string value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        string normalized = string.Join(' ', value.Split(' ', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
        return normalized.Length <= maxLength
            ? normalized
            : $"{normalized[..Math.Max(0, maxLength - 1)]}…";
    }

    private static bool PromptBool(string label, bool currentValue)
        => AnsiConsole.Prompt(new SelectionPrompt<string>()
            .Title($"{label} [[{(currentValue ? "Ano" : "Ne")}]]")
            .AddChoices(["Ano", "Ne"])) == "Ano";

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
        => AnsiConsole.Prompt(new TextPrompt<int>($"{label} [[{currentValue}]]")
            .DefaultValue(currentValue)
            .Validate(value => value >= minimum
                ? Spectre.Console.ValidationResult.Success()
                : Spectre.Console.ValidationResult.Error($"Zadej číslo větší nebo rovno {minimum}.")));

    private static string[] PromptList(string label, IReadOnlyCollection<string> currentValues)
    {
        string rawValue = PromptString(label, string.Join(",", currentValues), secret: false);
        return rawValue
            .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private static FTP CloneFtp(FTP source)
        => new()
        {
            Server = source.Server,
            Login = source.Login,
            Password = source.Password,
            Folder = [.. source.Folder],
        };

    private static void WaitForAnyKey(string message)
    {
        AnsiConsole.MarkupLine($"[grey]{Markup.Escape(message)}[/]");
        Console.ReadKey(intercept: true);
    }

    private static void AddActivity(DashboardState state, string message)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return;
        }

        if (state.RecentActivity.Count == 0 || !string.Equals(state.RecentActivity[^1].Message, message, StringComparison.Ordinal))
        {
            state.RecentActivity.Add((DateTimeOffset.Now, message));
        }

        while (state.RecentActivity.Count > 10)
        {
            state.RecentActivity.RemoveAt(0);
        }
    }

    private sealed class DashboardState
    {
        public ServiceSettings Settings { get; set; } = new();

        public SynchronizationProgressSnapshot Synchronization { get; set; } = new();

        public IReadOnlyList<string> LogLines { get; set; } = [];

        public bool IsBusy { get; set; }

        public string BusyOperation { get; set; } = string.Empty;

        public TestRunProgress LiveTestProgress { get; set; } = new();

        public TestRunSummary? LastTestSummary { get; set; }

        public List<(DateTimeOffset Time, string Message)> RecentActivity { get; } = [];
    }
}
