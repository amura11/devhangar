using System.Net;
using System.Net.Http.Headers;
using DevHangar.Core.Updates;

namespace DevHangar.Core.Tests.Updates;

public class HttpRegistryClientTests
{
    private static readonly ImageReference Image = new("ghcr.io", "o/devhangar", "latest");

    [Fact]
    public async Task GetDigest_ReadsTheDigestHeader()
    {
        using var http = new HttpClient(new ScriptedHandler(request => Manifest("sha256:abc")));
        var client = new HttpRegistryClient(http);

        var digest = await client.GetDigestAsync(Image, CancellationToken.None);

        Assert.Equal("sha256:abc", digest);
    }

    [Fact]
    public async Task GetDigest_WhenTheRegistryAsksForAToken_FetchesOneAnonymouslyAndRetries()
    {
        var handler = new ScriptedHandler(request =>
        {
            if (request.RequestUri?.AbsolutePath == "/token")
            {
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("{\"token\":\"t0k\"}") };
            }

            if (request.RequestUri?.Host == "ghcr.io" && request.Headers.Authorization is null)
            {
                return Challenge();
            }

            return request.Headers.Authorization?.Parameter == "t0k" ? Manifest("sha256:new") : new HttpResponseMessage(HttpStatusCode.Forbidden);
        });
        using var http = new HttpClient(handler);
        var client = new HttpRegistryClient(http);

        var digest = await client.GetDigestAsync(Image, CancellationToken.None);

        Assert.Equal("sha256:new", digest);
        Assert.Contains("scope=repository%3Ao%2Fdevhangar%3Apull", handler.Requests.Single(uri => uri.AbsolutePath == "/token").Query, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetDigest_WhenTheImageIsNotFound_ReturnsNull()
    {
        using var http = new HttpClient(new ScriptedHandler(request => new HttpResponseMessage(HttpStatusCode.NotFound)));
        var client = new HttpRegistryClient(http);

        Assert.Null(await client.GetDigestAsync(Image, CancellationToken.None));
    }

    private static HttpResponseMessage Manifest(string digest)
    {
        var response = new HttpResponseMessage(HttpStatusCode.OK);
        response.Headers.Add("Docker-Content-Digest", digest);

        return response;
    }

    private static HttpResponseMessage Challenge()
    {
        var response = new HttpResponseMessage(HttpStatusCode.Unauthorized);
        response.Headers.WwwAuthenticate.Add(new AuthenticationHeaderValue("Bearer", "realm=\"https://ghcr.io/token\",service=\"ghcr.io\",scope=\"repository:o/devhangar:pull\""));

        return response;
    }

    private sealed class ScriptedHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        public List<Uri> Requests { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add(request.RequestUri!);

            return Task.FromResult(respond(request));
        }
    }
}
