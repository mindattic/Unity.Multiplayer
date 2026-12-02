using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Unity.Multiplayer.Hosting.Cli.Provisioning.CloudVps;

namespace Unity.Multiplayer.Hosting.Cli.Provisioning.DigitalOcean;

/// <summary>
/// Real <see cref="ICloudVpsApiClient"/> for DigitalOcean: POSTs/GETs JSON against
/// <c>https://api.digitalocean.com/v2</c>. The exact field names here follow DigitalOcean's publicly
/// documented API as of this writing; DigitalOcean has changed field shapes before, so the opt-in
/// real-provider smoke test is what actually guards this against drift -- verify it still matches
/// DigitalOcean's live schema before relying on it for a real deploy.
/// </summary>
public sealed class HttpDigitalOceanApiClient : ICloudVpsApiClient
{
    private readonly HttpClient _http;

    /// <param name="http">
    /// An <see cref="HttpClient"/> whose <see cref="HttpClient.BaseAddress"/> is DigitalOcean's API
    /// root (<c>https://api.digitalocean.com/v2/</c>) and whose default headers already carry
    /// <c>Authorization: Bearer &lt;token&gt;</c>. Construct it from
    /// <see cref="Credentials.HostingCredentialStore.GetDigitalOceanCreds"/>; the token itself never
    /// appears in this class.
    /// </param>
    public HttpDigitalOceanApiClient(HttpClient http)
    {
        _http = http ?? throw new ArgumentNullException(nameof(http));
    }

    /// <inheritdoc />
    public async Task<string> EnsureSshKeyAsync(string name, string publicKey, CancellationToken ct)
    {
        string? existingId = await FindSshKeyAsync(name, publicKey, ct);
        if (existingId is not null)
        {
            return existingId;
        }

        HttpResponseMessage response = await _http.PostAsJsonAsync("account/keys", new { name, public_key = publicKey }, ct);
        if (response.StatusCode is HttpStatusCode.Conflict or HttpStatusCode.UnprocessableEntity)
        {
            // DigitalOcean answers 422 "SSH Key is already in use on your account" when the same key
            // material exists (possibly under another name), or another deploy created it meanwhile.
            string? raced = await FindSshKeyAsync(name, publicKey, ct);
            if (raced is not null)
            {
                return raced;
            }
        }

        await EnsureSuccessAsync(response, ct);
        JsonElement created = await ReadAsync(response, ct);
        return created.GetProperty("ssh_key").GetProperty("id").GetRawText();
    }

    /// <summary>
    /// Walks every page of <c>account/keys</c> and returns the id of the key with the same key
    /// material as <paramref name="publicKey"/>, else of the first key named <paramref name="name"/>.
    /// </summary>
    private async Task<string?> FindSshKeyAsync(string name, string publicKey, CancellationToken ct)
    {
        string? byName = null;
        for (int page = 1; ; page++)
        {
            JsonElement data = await GetAsync($"account/keys?per_page=200&page={page}", ct);
            if (!data.TryGetProperty("ssh_keys", out var keys) || keys.ValueKind != JsonValueKind.Array || keys.GetArrayLength() == 0)
            {
                break;
            }

            foreach (var key in keys.EnumerateArray())
            {
                if (key.TryGetProperty("public_key", out var material) && SshPublicKey.SameKey(material.GetString(), publicKey))
                {
                    return key.GetProperty("id").GetRawText();
                }

                if (byName is null && key.TryGetProperty("name", out var n) && n.GetString() == name)
                {
                    byName = key.GetProperty("id").GetRawText();
                }
            }

            bool hasNext = data.TryGetProperty("links", out var links)
                && links.ValueKind == JsonValueKind.Object
                && links.TryGetProperty("pages", out var pages)
                && pages.ValueKind == JsonValueKind.Object
                && pages.TryGetProperty("next", out var next)
                && next.ValueKind == JsonValueKind.String;
            if (!hasNext)
            {
                break;
            }
        }

        return byName;
    }

    /// <inheritdoc />
    public async Task<CloudVpsServer> CreateServerAsync(CloudVpsCreateRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        var body = new
        {
            name = request.Name,
            region = request.Region,
            size = request.Size,
            image = request.ImageSlug,
            ssh_keys = new object[] { ParseId(request.SshKeyId) },
            user_data = request.CloudInitUserData,
        };
        HttpResponseMessage response = await _http.PostAsJsonAsync("droplets", body, ct);
        await EnsureSuccessAsync(response, ct);
        JsonElement data = await ReadAsync(response, ct);
        return ParseDroplet(data.GetProperty("droplet"));
    }

    /// <inheritdoc />
    public async Task<CloudVpsServer> GetServerAsync(string serverId, CancellationToken ct)
    {
        JsonElement data = await GetAsync($"droplets/{serverId}", ct);
        return ParseDroplet(data.GetProperty("droplet"));
    }

    /// <inheritdoc />
    public async Task EnsureFirewallAsync(string serverId, IReadOnlyList<CloudVpsFirewallRule> rules, CancellationToken ct)
    {
        var body = new
        {
            name = $"mp-host-{serverId}",
            inbound_rules = rules.Select(r => new
            {
                protocol = r.Protocol.ToLowerInvariant(),
                ports = r.Port.ToString(),
                sources = new { addresses = new[] { "0.0.0.0/0", "::/0" } },
            }).ToArray(),
            outbound_rules = Array.Empty<object>(),
            droplet_ids = new object[] { ParseId(serverId) },
        };
        HttpResponseMessage response = await _http.PostAsJsonAsync("firewalls", body, ct);
        await EnsureSuccessAsync(response, ct);
    }

    /// <inheritdoc />
    public async Task DestroyServerAsync(string serverId, CancellationToken ct)
    {
        HttpResponseMessage response = await _http.DeleteAsync($"droplets/{serverId}", ct);
        if (response.StatusCode != HttpStatusCode.NotFound)
        {
            await EnsureSuccessAsync(response, ct);
        }
    }

    /// <inheritdoc />
    public async Task DeleteFirewallAsync(string serverId, CancellationToken ct)
    {
        string name = $"mp-host-{serverId}";
        JsonElement data = await GetAsync("firewalls", ct);
        if (!data.TryGetProperty("firewalls", out var firewalls) || firewalls.ValueKind != JsonValueKind.Array)
        {
            return;
        }

        foreach (var firewall in firewalls.EnumerateArray())
        {
            if (!firewall.TryGetProperty("name", out var n) || n.GetString() != name) continue;
            string firewallId = firewall.GetProperty("id").GetString() ?? throw new InvalidOperationException("DigitalOcean firewall id was null.");
            HttpResponseMessage response = await _http.DeleteAsync($"firewalls/{firewallId}", ct);
            if (response.StatusCode != HttpStatusCode.NotFound)
            {
                await EnsureSuccessAsync(response, ct);
            }

            return;
        }
    }

    private async Task<JsonElement> GetAsync(string path, CancellationToken ct)
    {
        HttpResponseMessage response = await _http.GetAsync(path, ct);
        await EnsureSuccessAsync(response, ct);
        return await ReadAsync(response, ct);
    }

    private static async Task<JsonElement> ReadAsync(HttpResponseMessage response, CancellationToken ct)
    {
        using var stream = await response.Content.ReadAsStreamAsync(ct);
        using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
        return doc.RootElement.Clone();
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken ct)
    {
        if (response.IsSuccessStatusCode) return;
        string body = await response.Content.ReadAsStringAsync(ct);
        throw new InvalidOperationException($"DigitalOcean API error ({(int)response.StatusCode}): {body}");
    }

    private static CloudVpsServer ParseDroplet(JsonElement droplet)
    {
        string id = droplet.GetProperty("id").GetRawText();
        string status = droplet.TryGetProperty("status", out var s) ? s.GetString() ?? "" : "";
        string? ip = null;
        if (droplet.TryGetProperty("networks", out var networks) && networks.TryGetProperty("v4", out var v4) && v4.ValueKind == JsonValueKind.Array)
        {
            foreach (var net in v4.EnumerateArray())
            {
                if (net.TryGetProperty("type", out var t) && t.GetString() == "public" && net.TryGetProperty("ip_address", out var ipEl))
                {
                    ip = ipEl.GetString();
                    break;
                }
            }
        }

        return new CloudVpsServer(id, ip, status);
    }

    private static long ParseId(string raw) =>
        long.TryParse(raw, out long id) ? id : throw new FormatException($"Expected a numeric DigitalOcean id, got '{raw}'.");
}
