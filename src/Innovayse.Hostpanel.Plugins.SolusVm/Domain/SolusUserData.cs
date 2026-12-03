namespace Innovayse.Hostpanel.Plugins.SolusVm.Domain;

/// <summary>
/// The cloud-init user data that authorizes the client's SSH key for root. The <c>ssh_keys</c> member of a create takes
/// the ids of keys stored in the panel, which would need a key to be stored first under some user; user data carries the
/// key in the create itself and leaves nothing behind in the panel.
/// </summary>
public static class SolusUserData
{
    /// <summary>
    /// The longest public key the plugin accepts, in characters.
    /// </summary>
    private const int MaxKeyLength = 16384;

    /// <summary>
    /// The key types a public key line may start with.
    /// </summary>
    private static readonly string[] KeyTypes =
    [
        "ssh-ed25519 ",
        "ssh-rsa ",
        "ecdsa-sha2-nistp256 ",
        "ecdsa-sha2-nistp384 ",
        "ecdsa-sha2-nistp521 ",
        "sk-ssh-ed25519@openssh.com ",
        "sk-ecdsa-sha2-nistp256@openssh.com ",
    ];

    /// <summary>
    /// Tells whether a text is one public key line the plugin can put into user data unchanged.
    /// </summary>
    /// <param name="key">The key the host sent.</param>
    /// <returns><see langword="true"/> for one printable ASCII line that starts with a known key type.</returns>
    public static bool IsValidKey(string key)
    {
        return key.Length <= MaxKeyLength
            && key.All(c => c >= ' ' && c <= '~' && c != '"' && c != '\\')
            && KeyTypes.Any(type => key.StartsWith(type, StringComparison.Ordinal));
    }

    /// <summary>
    /// Builds the user data for a key.
    /// </summary>
    /// <param name="key">A key that <see cref="IsValidKey"/> accepted, or <see langword="null"/> for none.</param>
    /// <returns>The cloud-config text, or <see langword="null"/> when there is no key.</returns>
    public static string? For(string? key)
    {
        if (key is null)
        {
            return null;
        }

        // The key is quoted, and IsValidKey refused quotes and backslashes, so it cannot end the YAML string early.
        return "#cloud-config\nusers:\n  - name: root\n    ssh_authorized_keys:\n      - \"" + key + "\"\n";
    }
}
