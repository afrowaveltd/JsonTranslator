using System.Text.Json;
using FluentFTP;
using JsonTranslator.Helpers;
using JsonTranslator.Models;

namespace JsonTranslator.Services;

/// <summary>
/// Provides translation file storage operations for FTP-hosted files.
/// </summary>
public sealed class FtpService : IFtpService
{
    private readonly ILogger<FtpService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="FtpService"/> class.
    /// </summary>
    /// <param name="logger">The logger.</param>
    public FtpService(ILogger<FtpService> logger)
    {
        _logger = logger;
    }

    /// <inheritdoc />
    public Task<bool> CheckIfDefaultExistsAsync(FTP ftp, string folder, string defaultLanguage)
        => CheckIfFileExistsAsync(ftp, folder, defaultLanguage);

    /// <inheritdoc />
    public Task<bool> CheckIfOldExistsAsync(FTP ftp, string folder)
        => CheckIfFileExistsAsync(ftp, folder, "old");

    /// <inheritdoc />
    public async Task<bool> CheckIfFileExistsAsync(FTP ftp, string folder, string languageId)
    {
        string remotePath = BuildRemotePath(folder, $"{languageId}.json");

        try
        {
            await using AsyncFtpClient client = CreateClient(ftp);
            await client.AutoConnect();
            return await client.FileExists(remotePath);
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "Unable to determine whether FTP file {RemotePath} exists on {Server}.", remotePath, ftp.Server);
            return false;
        }
    }

    /// <inheritdoc />
    public async Task<Dictionary<string, string>> GetLanguageAsync(FTP ftp, string folder, string languageCode)
    {
        if (!await CheckIfFileExistsAsync(ftp, folder, languageCode))
        {
            return [];
        }

        string remotePath = BuildRemotePath(folder, $"{languageCode}.json");
        string tempFile = Path.Combine(Path.GetTempPath(), $"jsontranslator-{Guid.NewGuid():N}.json");

        try
        {
            await using AsyncFtpClient client = CreateClient(ftp);
            await client.AutoConnect();
            await client.DownloadFile(tempFile, remotePath, FtpLocalExists.Overwrite, FtpVerify.Retry);

            await using FileStream stream = File.OpenRead(tempFile);
            Dictionary<string, string>? result = await JsonSerializer.DeserializeAsync<Dictionary<string, string>>(stream, TranslationJson.Default);
            return result ?? [];
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Unable to load FTP translation file {RemotePath} from {Server}.", remotePath, ftp.Server);
            return [];
        }
        finally
        {
            TryDeleteTempFile(tempFile);
        }
    }

    /// <inheritdoc />
    public async Task StoreLanguageAsync(FTP ftp, string folder, string languageCode, Dictionary<string, string> data)
    {
        string remotePath = BuildRemotePath(folder, $"{languageCode}.json");

        try
        {
            byte[] payload = JsonSerializer.SerializeToUtf8Bytes(data, TranslationJson.Default);
            await using AsyncFtpClient client = CreateClient(ftp);
            await client.AutoConnect();
            await client.UploadBytes(payload, remotePath, FtpRemoteExists.Overwrite, createRemoteDir: true, token: default);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Unable to store FTP translation file {RemotePath} on {Server}.", remotePath, ftp.Server);
        }
    }

    private static AsyncFtpClient CreateClient(FTP ftp)
    {
        AsyncFtpClient client = new(ftp.Server, ftp.Login, ftp.Password);
        client.Config.ValidateAnyCertificate = true;
        return client;
    }

    private static string BuildRemotePath(string folder, string fileName)
        => $"{folder.TrimEnd('/')}/{fileName}";

    private void TryDeleteTempFile(string tempFile)
    {
        try
        {
            if (File.Exists(tempFile))
            {
                File.Delete(tempFile);
            }
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "Unable to delete temporary file {TempFile}.", tempFile);
        }
    }
}