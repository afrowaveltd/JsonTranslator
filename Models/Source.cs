using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JsonTranslator.Models;

/// <summary>
/// Represents one translation source location.
/// </summary>
public sealed record Source
{
    /// <summary>
    /// Gets or sets the source kind.
    /// </summary>
    public Sources SourceType { get; init; }

    /// <summary>
    /// Gets or sets the FTP configuration for FTP-backed sources.
    /// </summary>
    public FTP? FtpSettings { get; init; }

    /// <summary>
    /// Gets or sets the remote FTP folder path.
    /// </summary>
    public string FTPFolder { get; init; } = string.Empty;

    /// <summary>
    /// Gets or sets the local folder path.
    /// </summary>
    public string File { get; init; } = string.Empty;
}

/// <summary>
/// Defines the supported source storage kinds.
/// </summary>
public enum Sources
{
    /// <summary>
    /// A remote FTP folder.
    /// </summary>
    Ftp,

    /// <summary>
    /// A local folder on disk.
    /// </summary>
    Folder,
}