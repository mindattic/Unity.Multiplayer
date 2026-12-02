namespace Unity.Multiplayer.Hosting.Cli.Provisioning.CloudVps;

/// <summary>
/// Compares OpenSSH public keys by their key material (<c>type base64</c>), ignoring the trailing
/// comment and whitespace, so a provider's stored copy of a key matches the local one even when the
/// provider kept it under a different name or rewrote its comment.
/// </summary>
internal static class SshPublicKey
{
    public static bool SameKey(string? a, string? b)
    {
        string? left = Material(a);
        return left is not null && left == Material(b);
    }

    private static string? Material(string? key)
    {
        if (string.IsNullOrWhiteSpace(key)) return null;
        string[] parts = key.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        return parts.Length >= 2 ? parts[0] + " " + parts[1] : null;
    }
}
