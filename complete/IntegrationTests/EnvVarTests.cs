using Aspire.Hosting;
using Microsoft.Extensions.Logging.Abstractions;

namespace MyWeatherHub.Tests;

[TestClass]
public class EnvVarTests
{
    [TestMethod]
    public async Task WebResourceEnvVarsResolveToApiService()
    {
        var appHost = await DistributedApplicationTestingBuilder
            .CreateAsync<Projects.AppHost>();

        var frontend = (IResourceWithEnvironment)appHost.Resources
            .Single(static r => r.Name == "myweatherhub");

        var executionContext = new DistributedApplicationExecutionContext(
            DistributedApplicationOperation.Publish);
        var result = await ExecutionConfigurationBuilder
            .Create(frontend)
            .WithEnvironmentVariablesConfig()
            .BuildAsync(executionContext, NullLogger.Instance);

        CollectionAssert.Contains(result.EnvironmentVariables.ToArray(),
            new KeyValuePair<string, string>(
                key: "services__api__https__0",
                value: "{api.bindings.https.url}"));
    }
}
