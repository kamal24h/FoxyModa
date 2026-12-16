using System.Net.Http.Headers;
using FoxyModa.Identity.Application;

// Local-only substitute for a phone. Never enable via a request parameter.
internal sealed class LocalInbox : IMobileDelivery, IDisposable
{
    private readonly string directory = Directory.CreateTempSubdirectory("foxymoda-").FullName;
    public LocalInbox(ILogger<LocalInbox> log) => log.LogInformation("Development SMS inbox: {Path}", directory);
    public async Task SendAsync(string mobile, string code, CancellationToken cancellation)
    {
        var path = Path.Combine(directory, Guid.NewGuid() + ".txt");
        await File.WriteAllTextAsync(path, $"***{mobile[^Math.Min(4,mobile.Length)..]}: {code}", cancellation);
        _ = Remove(path);
    }
    private static async Task Remove(string path)
    {
        await Task.Delay(TimeSpan.FromMinutes(2));
        try { File.Delete(path); } catch (IOException) { }
    }
    public void Dispose() { try { Directory.Delete(directory, true); } catch (IOException) { } }
}

internal sealed class SmsGateway(IHttpClientFactory factory, Uri url, string token) : IMobileDelivery
{
    public async Task SendAsync(string mobile, string code, CancellationToken cancellation)
    {
        using var client = factory.CreateClient("sms");
        using var request = new HttpRequestMessage(HttpMethod.Post, url) { Content = JsonContent.Create(new { mobile, code }) };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var response = await client.SendAsync(request, cancellation);
        response.EnsureSuccessStatusCode();
    }
}
