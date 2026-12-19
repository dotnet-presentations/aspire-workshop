using Aspire.Hosting.Foundry;

var builder = DistributedApplication.CreateBuilder(args);

var invalidationKey = builder.AddParameter("ApiCacheInvalidationKey");	

var cache = builder.AddRedis("cache")
	.WithClearCommand()
	.WithRedisInsight();

var weatherApi = builder.AddExternalService("weather-api", "https://api.weather.gov");

var api = builder.AddDotnetProject("api", "../Api/Api.csproj")
	.WithApiCacheInvalidation(invalidationKey)
	.WithReference(weatherApi)
	.WithReference(cache);

var postgres = builder.AddPostgres("postgres")
	.WithImageTag("17.6");

if (!string.Equals(
		builder.Configuration["UsePostgresDataVolume"],
		"false",
		StringComparison.OrdinalIgnoreCase))
{
	postgres.WithDataVolume(isReadOnly: false);
}

var weatherDb = postgres.AddDatabase("weatherdb");

// Add IT-Tools Docker container
var itTools = builder.AddContainer("it-tools", "corentinth/it-tools")
	.WithHttpEndpoint(8090, 80)
	.WithExternalHttpEndpoints();

// Add Microsoft Foundry project and model deployment
var foundry = builder.AddFoundry("foundry");
var aiProject = foundry.AddProject("ai");
var chat = aiProject.AddModelDeployment("chat", FoundryModel.OpenAI.Gpt5Mini);

var web = builder.AddDotnetProject("myweatherhub", "../MyWeatherHub/MyWeatherHub.csproj")
								 .WithReference(api)
								 .WithReference(weatherDb)
								 .WithReference(foundry)
								 .WithReference(aiProject)
								 .WithReference(chat)
								 .WaitFor(postgres)
								 .WithExternalHttpEndpoints();

builder.AddHealthChecksUI("healthchecks")
.WaitFor(web)
.WithReference(web)
.WaitFor(api)
.WithReference(api);


builder.Build().Run();
