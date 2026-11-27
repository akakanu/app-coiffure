namespace AppCoiffure.Infrastructure;

/// <summary>
/// Sonde du HEALTHCHECK Docker. L'image « chiseled » n'a ni shell ni curl : le conteneur relance
/// donc l'application avec l'argument « healthcheck », qui interroge l'instance en cours puis s'arrête.
/// </summary>
public static class HealthProbe
{
    public const string Argument = "healthcheck";

    /// <summary>URL de /health/ready sur le premier port HTTP déclaré (ASPNETCORE_HTTP_PORTS, 8080 par défaut).</summary>
    public static Uri ReadyUrl(string httpPorts)
    {
        var port = string.IsNullOrWhiteSpace(httpPorts) ? "8080" : httpPorts.Split(';', ',')[0].Trim();
        return new Uri($"http://localhost:{port}/health/ready");
    }

    /// <summary>Code de sortie attendu par Docker : 0 si l'application est prête, 1 sinon.</summary>
    public static async Task<int> RunAsync(HttpClient client, Uri url)
    {
        try
        {
            using var response = await client.GetAsync(url);
            return response.IsSuccessStatusCode ? 0 : 1;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return 1;
        }
    }
}
