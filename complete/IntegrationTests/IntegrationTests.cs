using System.Net.Http.Json;
using System.Text.Json;

namespace MyWeatherHub.Tests;

[TestClass]
public class IntegrationTests
{
    [TestMethod]
    public async Task TestApiGetZones()
    {
        var appHost = await DistributedApplicationTestingBuilder
            .CreateAsync<Projects.AppHost>(["UsePostgresDataVolume=false"]);

        appHost.Services.ConfigureHttpClientDefaults(clientBuilder =>
        {
            clientBuilder.AddStandardResilienceHandler();
        });

        await using var app = await appHost.BuildAsync();
        var resourceNotificationService = app.Services.GetRequiredService<ResourceNotificationService>();
        await app.StartAsync().WaitAsync(TimeSpan.FromSeconds(180));

        var httpClient = app.CreateHttpClient("api");

        await resourceNotificationService
            .WaitForResourceHealthyAsync("api")
            .WaitAsync(TimeSpan.FromSeconds(30));

        var response = await httpClient.GetAsync("/zones");
        response.EnsureSuccessStatusCode();
        var zones = await response.Content.ReadFromJsonAsync<Zone[]>();
        Assert.IsNotNull(zones);
        Assert.IsTrue(zones.Length > 0);
    }

    [TestMethod]
    public async Task TestWebAppHomePage()
    {
        var appHost = await DistributedApplicationTestingBuilder
            .CreateAsync<Projects.AppHost>(["UsePostgresDataVolume=false"]);

        appHost.Services.ConfigureHttpClientDefaults(clientBuilder =>
        {
            clientBuilder.AddStandardResilienceHandler();
        });

        await using var app = await appHost.BuildAsync();
        var resourceNotificationService = app.Services.GetRequiredService<ResourceNotificationService>();
        await app.StartAsync().WaitAsync(TimeSpan.FromSeconds(180));

        var httpClient = app.CreateHttpClient("myweatherhub");

        await resourceNotificationService
            .WaitForResourceHealthyAsync("myweatherhub")
            .WaitAsync(TimeSpan.FromSeconds(30));

        var response = await httpClient.GetAsync("/");
        response.EnsureSuccessStatusCode();
        var content = await response.Content.ReadAsStringAsync();
        Assert.IsTrue(content.Contains("MyWeatherHub"));

        foreach (var resourceName in new[] { "api", "myweatherhub" })
        {
            using var probeClient = app.CreateHttpClient(resourceName, "healthchecks");
            using var probeResponse = await probeClient.GetAsync("/health");
            Assert.AreEqual("application/json", probeResponse.Content.Headers.ContentType?.MediaType, resourceName);

            var report = await probeResponse.Content.ReadFromJsonAsync<JsonElement>();
            Assert.IsTrue(report.TryGetProperty("entries", out _), resourceName);
        }
    }
}

public record Zone(string Key, string Name, string State);
