using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace DevHangar.Core.Updates;

/// <summary>
/// Asks a Docker registry (the v2 API that GHCR and Docker Hub both speak) for the digest behind a tag, without
/// downloading the image. Works for public images, getting an anonymous pull token when the registry asks for one.
/// </summary>
public sealed partial class HttpRegistryClient(HttpClient http) : IRegistryClient
{
    private const string DigestHeader = "Docker-Content-Digest";

    private static readonly string[] ManifestTypes =
    [
        "application/vnd.oci.image.index.v1+json",
        "application/vnd.docker.distribution.manifest.list.v2+json",
        "application/vnd.oci.image.manifest.v1+json",
        "application/vnd.docker.distribution.manifest.v2+json",
    ];

    public async Task<string?> GetDigestAsync(ImageReference image, CancellationToken cancellationToken)
    {
        var uri = BuildManifestUri(image);

        using var first = await SendAsync(uri, null, cancellationToken);

        if (first.StatusCode == HttpStatusCode.Unauthorized)
        {
            var token = await GetTokenAsync(first, image, cancellationToken);

            using var authorized = await SendAsync(uri, token, cancellationToken);

            return ReadDigest(authorized);
        }

        return ReadDigest(first);
    }

    private static Uri BuildManifestUri(ImageReference image)
    {
        var host = image.Registry == ImageReference.DockerHub ? "registry-1.docker.io" : image.Registry;

        return new Uri($"https://{host}/v2/{image.Repository}/manifests/{image.Tag}");
    }

    private async Task<HttpResponseMessage> SendAsync(Uri uri, string? token, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Head, uri);

        foreach (var type in ManifestTypes)
        {
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue(type));
        }

        if (token is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        return await http.SendAsync(request, cancellationToken);
    }

    private async Task<string?> GetTokenAsync(HttpResponseMessage challenge, ImageReference image, CancellationToken cancellationToken)
    {
        var header = challenge.Headers.WwwAuthenticate.FirstOrDefault(value => value.Scheme == "Bearer");

        if (header?.Parameter is null)
        {
            return null;
        }

        var parameters = ReadChallengeParameters(header.Parameter);

        if (!parameters.TryGetValue("realm", out var realm))
        {
            return null;
        }

        var scope = parameters.GetValueOrDefault("scope") ?? $"repository:{image.Repository}:pull";
        var service = parameters.GetValueOrDefault("service");
        var tokenUri = $"{realm}?scope={Uri.EscapeDataString(scope)}" + (service is null ? "" : $"&service={Uri.EscapeDataString(service)}");

        using var response = await http.GetAsync(new Uri(tokenUri), cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        await using var body = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var document = await JsonDocument.ParseAsync(body, cancellationToken: cancellationToken);

        return ReadToken(document.RootElement);
    }

    private static string? ReadToken(JsonElement root)
    {
        foreach (var name in new[] { "token", "access_token" })
        {
            if (root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String)
            {
                return value.GetString();
            }
        }

        return null;
    }

    private static Dictionary<string, string> ReadChallengeParameters(string parameter)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (Match match in ChallengeParameter().Matches(parameter))
        {
            result[match.Groups["key"].Value] = match.Groups["value"].Value;
        }

        return result;
    }

    private static string? ReadDigest(HttpResponseMessage response)
    {
        if (!response.IsSuccessStatusCode || !response.Headers.TryGetValues(DigestHeader, out var values))
        {
            return null;
        }

        return values.FirstOrDefault();
    }

    [GeneratedRegex(@"(?<key>\w+)=""(?<value>[^""]*)""", RegexOptions.None, matchTimeoutMilliseconds: 1000)]
    private static partial Regex ChallengeParameter();
}
