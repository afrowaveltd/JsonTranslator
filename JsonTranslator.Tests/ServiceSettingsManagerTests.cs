using JsonTranslator.Models;
using JsonTranslator.Services;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using NSubstitute;

namespace JsonTranslator.Tests;

public sealed class ServiceSettingsManagerTests : IDisposable
{
    private readonly string _tempDirectory = Path.Combine(Path.GetTempPath(), $"jsontranslator-settings-{Guid.NewGuid():N}");

    [Fact]
    public async Task SaveAsync_ThenLoadAsync_RoundTripsRuntimeSettings()
    {
        Directory.CreateDirectory(_tempDirectory);
        IHostEnvironment hostEnvironment = Substitute.For<IHostEnvironment>();
        hostEnvironment.ContentRootPath.Returns(_tempDirectory);
        JsonServiceSettingsManager manager = new(hostEnvironment, Substitute.For<ILogger<JsonServiceSettingsManager>>());
        ServiceSettings expected = new()
        {
            DefaultLanguage = "en",
            IgnoreLanguages = ["cs"],
            PreferredAlternatives = 2,
            PollInterval = TimeSpan.FromMinutes(15),
            Folders = ["D:/translations"],
            Servers = [new Servers { Address = "https://server.example", UseKey = true, Key = "secret" }],
            FTPs = [new FTP { Server = "ftp://server.example", Folder = ["translations"], Login = "user", Password = "password" }],
        };

        await manager.SaveAsync(expected);
        ServiceSettings actual = await manager.LoadAsync();

        Assert.Equal(expected.DefaultLanguage, actual.DefaultLanguage);
        Assert.Equal(expected.IgnoreLanguages, actual.IgnoreLanguages);
        Assert.Equal(expected.PreferredAlternatives, actual.PreferredAlternatives);
        Assert.Equal(expected.PollInterval, actual.PollInterval);
        Assert.Equal(expected.Folders, actual.Folders);
        Assert.Equal(expected.Servers.Single().Address, actual.Servers.Single().Address);
        Assert.Equal(expected.FTPs.Single().Server, actual.FTPs.Single().Server);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDirectory))
        {
            Directory.Delete(_tempDirectory, recursive: true);
        }
    }
}
