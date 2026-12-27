using System.ComponentModel.DataAnnotations;

namespace Api.Options;

public sealed class EmailOptions
{
    public string Host { get; init; } = "";
    [Range(1, 65535)] public int Port { get; init; } = 587;
    /// <summary>Requires an encrypted connection. Turn it off only for a local test server.</summary>
    public bool UseTls { get; init; } = true;
    public string UserName { get; init; } = "";
    public string Password { get; init; } = "";
    public string From { get; init; } = "";
    public string FromName { get; init; } = "Mádela";
}
