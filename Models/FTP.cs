using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JsonTranslator.Models;

/// <summary>
/// Represents one FTP storage definition.
/// </summary>
public sealed class FTP
{
    /// <summary>
    /// Gets or sets the FTP server address.
    /// </summary>
    public string Server { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the folders hosted on the FTP server.
    /// </summary>
    public List<string> Folder { get; set; } = [];

    /// <summary>
    /// Gets or sets the login user name.
    /// </summary>
    public string Login { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the login password.
    /// </summary>
    public string Password { get; set; } = string.Empty;
}