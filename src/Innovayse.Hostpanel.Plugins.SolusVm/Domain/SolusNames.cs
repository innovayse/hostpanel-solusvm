namespace Innovayse.Hostpanel.Plugins.SolusVm.Domain;

/// <summary>
/// The server names the plugin accepts. The name is sent as the server's host name (<c>name</c>), so only a lower case
/// host name is accepted: labels of letters, digits and inner hyphens, separated by dots.
/// </summary>
public static class SolusNames
{
    /// <summary>
    /// The longest host name, in characters.
    /// </summary>
    private const int MaxLength = 253;

    /// <summary>
    /// The longest label of a host name, in characters.
    /// </summary>
    private const int MaxLabelLength = 63;

    /// <summary>
    /// Tells whether a name can be sent as a host name.
    /// </summary>
    /// <param name="name">The name the host chose.</param>
    /// <returns><see langword="true"/> for a well formed lower case host name.</returns>
    public static bool IsValid(string? name)
    {
        if (string.IsNullOrEmpty(name) || name.Length > MaxLength)
        {
            return false;
        }

        return name.Split('.').All(IsValidLabel);
    }

    /// <summary>
    /// Tells whether one label of a host name is well formed.
    /// </summary>
    /// <param name="label">The label.</param>
    /// <returns><see langword="true"/> for 1 to 63 lower case letters, digits and inner hyphens.</returns>
    private static bool IsValidLabel(string label)
    {
        return label.Length is > 0 and <= MaxLabelLength
            && label[0] != '-'
            && label[^1] != '-'
            && label.All(c => char.IsAsciiLetterLower(c) || char.IsAsciiDigit(c) || c == '-');
    }
}
