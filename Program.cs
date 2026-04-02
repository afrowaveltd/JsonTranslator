using JsonTranslator;
using JsonTranslator.Models;
using JsonTranslator.Services;
using Microsoft.Extensions.Options;
using Serilog;
using Serilog.Events;

ApplicationMode applicationMode = ApplicationModeResolver.Resolve(
    args,
    Environment.UserInteractive,
    Console.IsInputRedirected,
    Console.IsOutputRedirected);

HostApplicationBuilder builder = Host.CreateApplicationBuilder(args);
builder.Configuration.AddJsonFile("service-settings.json", optional: applicationMode == ApplicationMode.Configure, reloadOnChange: true);

string logDirectory = Path.Combine(builder.Environment.ContentRootPath, "Log");
Directory.CreateDirectory(logDirectory);

OptionsBuilder<ServiceSettings> settingsOptions = builder.Services
    .AddOptions<ServiceSettings>()
    .Bind(builder.Configuration.GetSection("ServiceSettings"))
    .ValidateDataAnnotations()
    .Validate(settings => settings.Servers.Length > 0, "At least one translation server must be configured.")
    .Validate(settings => !string.IsNullOrWhiteSpace(settings.DefaultLanguage), "DefaultLanguage must be configured.")
    .Validate(settings => settings.PollInterval > TimeSpan.Zero, "PollInterval must be greater than zero.");

if (applicationMode != ApplicationMode.Configure)
{
    settingsOptions.ValidateOnStart();
}

builder.Services.AddSerilog((serviceProvider, loggerConfiguration) =>
{
    loggerConfiguration
        .MinimumLevel.Information()
        .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
        .Enrich.FromLogContext()
        .WriteTo.File(Path.Combine(logDirectory, "log.txt"), rollingInterval: RollingInterval.Day);
});

builder.Services.AddHttpClient(nameof(TranslationServerClient), client =>
{
    client.Timeout = TimeSpan.FromSeconds(30);
});

builder.Services.AddSingleton<IServiceSettingsManager, JsonServiceSettingsManager>();
builder.Services.AddSingleton<IFileService, FileService>();
builder.Services.AddSingleton<IFtpService, FtpService>();
builder.Services.AddSingleton<ITranslationServerClient, TranslationServerClient>();
builder.Services.AddSingleton<IApiService, ApiService>();
builder.Services.AddSingleton<ISourcesService, SourcesService>();
builder.Services.AddSingleton<ISynchronizationMonitor, SynchronizationMonitor>();
builder.Services.AddSingleton<ILogTailService, FileLogTailService>();
builder.Services.AddSingleton<ITranslationSynchronizationService, TranslationSynchronizationService>();
builder.Services.AddSingleton<ITestReportParser, TrxTestReportParser>();
builder.Services.AddSingleton<ITestExecutionService, DotNetTestExecutionService>();
builder.Services.AddSingleton<ITextModeApplication, TextModeApplication>();

if (applicationMode != ApplicationMode.Configure)
{
    builder.Services.AddHostedService<Worker>();
}

using IHost host = builder.Build();
switch (applicationMode)
{
    case ApplicationMode.Configure:
        await host.Services.GetRequiredService<IServiceSettingsManager>().ConfigureInteractivelyAsync();
        break;
    case ApplicationMode.Text:
        TextModeCommand command = await host.Services.GetRequiredService<ITextModeApplication>().RunAsync();
        if (command == TextModeCommand.RunWorker)
        {
            await host.RunAsync();
        }

        break;
    default:
        await host.RunAsync();
        break;
}