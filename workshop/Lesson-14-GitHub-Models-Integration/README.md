# Microsoft Foundry Integration with Aspire

## Introduction

Microsoft Foundry provides managed access to foundation models through Azure AI infrastructure. In this module, you'll integrate a Foundry project and model deployment with our Weather Hub application to enhance the weather forecast experience with AI-powered background selection.

## 🤖 What is Microsoft Foundry?

Microsoft Foundry provides foundation models including:

- **GPT-4o and GPT-4o mini** for chat completions
- **Phi-3 models** for lightweight AI tasks
- **Other foundation models** for various AI scenarios

The integration uses your GitHub authentication, making it seamless for developers already using GitHub.

### 📚 Helpful Resources

Before we begin, see the **[Microsoft Foundry documentation](https://learn.microsoft.com/azure/ai-foundry/)** and **[Aspire Azure AI Foundry integration](https://aspire.dev/integrations/cloud/azure/azure-ai-foundry/azure-ai-foundry-host/)**.

## 🛠️ Setting Up Microsoft Foundry Integration

### Prerequisites

1. An Azure subscription
1. Permission to create a Foundry resource and deploy a model
1. A Microsoft Entra login available to Aspire and the local application
1. The Azure account granted the required Cognitive Services role

### Authenticate locally

Sign in to Azure with an identity that can access the Foundry project:

```bash
az login
```

Do not commit Azure keys, connection secrets, or account-specific endpoint values. The Foundry project resource supplies the endpoint and Aspire uses Microsoft Entra credentials for the local/runtime identity.

If Azure identity or role access is missing, the application logs a setup diagnostic and falls back to a Cloudy forecast background. Invalid or insufficient credentials produce a provider authorization error; sign in again or add the required role and restart the AppHost.

Configure the Azure provisioning values locally before starting the AppHost:

```bash
aspire secret set Azure:SubscriptionId "<subscription-id>"
aspire secret set Azure:Location "<azure-region>"
aspire secret set Azure:ResourceGroup "<resource-group-name>"
```

The subscription, location, and resource group are required when Foundry resources are provisioned in Azure. For an existing Foundry resource, use the project/resource options supported by `AddFoundry(...).AsExisting(...)` instead of provisioning a new resource.

### Step 1: Add the Foundry Package to AppHost

First, add the Microsoft Foundry hosting integration package to the AppHost project:

1. Navigate to your project directory

1. Use the Aspire CLI to add the Microsoft Foundry hosting integration:

```bash
aspire add foundry
```

This command adds the `Aspire.Hosting.Foundry` package reference to your AppHost project and restores packages.

### Step 2: Add Foundry to AppHost

Now add a Foundry project and model deployment:

1. Open your `AppHost/AppHost.cs` file
1. Add the Microsoft Foundry project and model deployment:

```csharp
using Aspire.Hosting.Foundry;

var builder = DistributedApplication.CreateBuilder(args);

...

// Add Microsoft Foundry project and model deployment
var foundry = builder.AddFoundry("foundry");
var aiProject = foundry.AddProject("ai");
var chat = aiProject.AddModelDeployment("chat", FoundryModel.OpenAI.Gpt5Mini);

...

var web = builder.AddProject<Projects.MyWeatherHub>("myweatherhub")
    .WithReference(api)
    .WithReference(weatherDb)
    .WithReference(foundry)
    .WithReference(aiProject)
    .WithReference(chat)
    .WaitFor(postgres)
    .WithExternalHttpEndpoints();
```

### Step 3: Update Project Dependencies

Add the necessary NuGet packages to your MyWeatherHub project:

1. Open your `MyWeatherHub/MyWeatherHub.csproj` file
1. Add the following package references:

```xml
<PackageReference Include="Aspire.Azure.AI.Extensions.OpenAI" Version="17.0.2-preview.1.26615.6" />
<PackageReference Include="Microsoft.Extensions.AI" Version="10.10.0" />
<PackageReference Include="Microsoft.Extensions.AI.OpenAI" Version="10.10.1" />
```

### Step 4: Configure AI Services in MyWeatherHub

Update your `MyWeatherHub/Program.cs` to configure the AI services:

```csharp
using MyWeatherHub;
using MyWeatherHub.Components;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.Services.AddHttpClient<NwsManager>(client =>
{
    client.BaseAddress = new("https+http://api");
});

// Add Microsoft Foundry project chat client
builder.AddAzureProjectOpenAIClient("ai")
       .AddChatClient("chat");

// Register the ForecastSummarizer service
builder.Services.AddScoped<ForecastSummarizer>();

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddMemoryCache();

builder.AddNpgsqlDbContext<MyWeatherContext>(connectionName: "weatherdb");

var app = builder.Build();

// Rest of your application configuration...
```

### Step 5: Create the ForecastSummarizer Service

Create a new file `MyWeatherHub/ForecastSummarizer.cs`:

```csharp
using Microsoft.Extensions.AI;

namespace MyWeatherHub;

public class ForecastSummarizer(IChatClient chatClient, ILogger<ForecastSummarizer> logger)
{
    public async Task<string> SummarizeForecastAsync(string forecasts)
    {
        var prompt = $"""
            You are a weather assistant. Summarize the following forecast 
            as one of the following conditions: Sunny, Cloudy, Rainy, Snowy.  
            Only those four values are allowed. Be as concise as possible.  
            I want a 1-word response with one of these options: Sunny, Cloudy, Rainy, Snowy.

            The forecast is: {forecasts}
            """;

        try
        {
            var response = await chatClient.GetResponseAsync(prompt);

            if (string.IsNullOrEmpty(response.Text))
            {
                logger.LogWarning("Microsoft Foundry returned an empty response for the forecast summary.");
                return "Cloudy";
            }

            var condition = response.Text switch
            {
                string s when s.Contains("Snowy", StringComparison.OrdinalIgnoreCase) => "Snowy",
                string s when s.Contains("Rainy", StringComparison.OrdinalIgnoreCase) => "Rainy",
                string s when s.Contains("Cloudy", StringComparison.OrdinalIgnoreCase) => "Cloudy",
                string s when s.Contains("Sunny", StringComparison.OrdinalIgnoreCase) => "Sunny",
                string s when s.Contains("Clear", StringComparison.OrdinalIgnoreCase) => "Sunny",
                _ => "Cloudy"
            };

            return condition;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Microsoft Foundry could not summarize the forecast. Verify Azure login and Cognitive Services access.");
            return "Cloudy";
        }
    }
}
```

### Step 6: Update the Home Component

Update your `Components/Pages/Home.razor` to use the AI-powered forecast summarization:

1. Add the ForecastSummarizer injection at the top:

```razor
@inject ForecastSummarizer Summarizer
```

1. Add a property to store the AI summary:

```csharp
@code {
    // ... existing properties ...
    
    string Summary { get; set; } = string.Empty;
    int randomBackground = new Random().Next(1, 4);
    
    // ... rest of existing code ...
}
```

1. Update the `SelectZone` method to use AI summarization:

```csharp
private async Task SelectZone(Zone zone)
{
    SelectedZone = zone;
    IsLoading = true;
    StateHasChanged();
    await Task.Delay(50);

    try
    {
        IsLoading = false;
        Forecast = await NwsManager.GetForecastByZoneAsync(zone.Key);
        Error = string.Empty;
    }
    catch (Exception ex)
    {
        IsLoading = false;
        Logger.LogError(ex, "Error getting forecast for {0}({1})", zone.Name, zone.Key);
        Forecast = null!;
        Error = $"Unable to locate weather for {SelectedZone.Name}({SelectedZone.Key})";
    }

    if (string.IsNullOrEmpty(Error))
    {
        Summary = await Summarizer.SummarizeForecastAsync(Forecast.FirstOrDefault().DetailedForecast);
    } 
}
```

1. Update the forecast display to use the AI summary for background selection:

```razor
@if (SelectedZone != null && Forecast != null)
{
    <div class="forecast-background-container" 
         style="background-image: url('img/@(Summary.ToLowerInvariant())/@(randomBackground).jpg');">
        <h3 class="weather-headline">
            Weather for @SelectedZone.Name<text>, </text> @SelectedZone.State (@SelectedZone.Key)
        </h3>
        <div class="row row-cols-1 row-cols-md-4 g-4">
            @foreach (var forecast in Forecast.Take(8))
            {
                <div class="col">
                    <div class="card forecast-card">
                        <div class="card-header">@forecast.Name</div>
                        <div class="card-body">@forecast.DetailedForecast</div>
                    </div>
                </div>
            }
        </div>
    </div>
}
```

## 🎨 Weather Background Images

We've already prepared weather-themed background images for you! The project includes an `img` folder in `MyWeatherHub/wwwroot/img/` with the following structure:

- `sunny/` - containing sunny weather background images
- `cloudy/` - containing cloudy weather background images  
- `rainy/` - containing rainy weather background images
- `snowy/` - containing snowy weather background images

Each folder contains multiple background images that the AI will randomly select from based on its weather analysis, creating a dynamic and visually appealing experience.

## 🧪 Testing the Integration

1. **Set up Microsoft Foundry access**: Sign in to Azure and grant the runtime identity access to the Foundry project
1. **Run the application**: Use `dotnet run` or the Aspire dashboard
1. **Test AI integration**: Select different weather zones and observe:
   - The AI analyzing weather forecasts
   - Dynamic background selection based on AI analysis
   - The display showing which background the AI selected

## 🔧 Customization

### Customizing the AI Prompt

You can customize the AI behavior by modifying the prompt in `ForecastSummarizer.cs`:

```csharp
var prompt = $"""
    You are a weather expert analyzing forecasts for background image selection.
    Based on the forecast, determine the most appropriate background theme.
    
    Available options: Sunny, Cloudy, Rainy, Snowy
    Consider dominant weather patterns and time of day.
    
    Forecast: {forecasts}
    
    Respond with only one word from the available options.
    """;
```

## 🚀 Advanced Features

### Error Handling and Fallbacks

The implementation includes robust error handling:

- Default to "Cloudy" background if AI fails
- Graceful degradation when Microsoft Foundry is unavailable
- Logging for debugging AI responses

### Performance Considerations

- AI calls are made only when selecting new zones
- Results could be cached for repeated zone selections
- Background image loading is optimized with CSS

## 🔍 Monitoring and Observability

The Microsoft Foundry resources will appear in your Aspire dashboard:

- Monitor AI model usage and response times
- View connection status and health
- Debug configuration issues

## Next Steps

Now that you have Microsoft Foundry integrated:

1. **Experiment with different models** - Try other available models for different use cases
1. **Add more AI features** - Consider adding weather recommendations or alerts
1. **Implement caching** - Cache AI responses to improve performance
1. **Add user preferences** - Let users choose between manual and AI background selection

## 🤖 Agentic Development with Aspire

In this module, you added AI as a *feature* of your app. Aspire also makes AI your *development partner*. While Microsoft Foundry powers your weather backgrounds, the Aspire **agentic development** workflow lets AI assistants operate on your entire running system.

### From Copilot to Co-Developer

Traditional AI coding assistants suggest code. Aspire-connected agents go further:

| Capability | Traditional AI | Aspire-Connected Agent |
|-----------|---------------|----------------------|
| Code suggestions | ✅ | ✅ |
| Read source files | ✅ | ✅ |
| Query live resource states | ❌ | ✅ |
| Read real-time logs & traces | ❌ | ✅ |
| Run dashboard commands | ❌ | ✅ |
| Discover integrations & endpoints | ❌ | ✅ |

### How It Works

When you run `aspire mcp init` (covered in [Module #6](../Lesson-06-Telemetry/README.md)), your AI assistant connects to the Aspire MCP server. From there, it can reason about your *running* application — not just your source code.

### Real-World Agentic Scenarios

Here are practical examples using your Weather Hub application:

#### Scenario 1: Debugging a Failing Forecast

You ask your AI agent: *"The Philadelphia forecast is failing — why?"*

The agent:
1. Queries the Aspire dashboard for the `api` resource status
2. Reads recent structured logs filtered by "Philadelphia"
3. Finds the `NwsManagerDiagnostics.failedRequestCounter` spike
4. Checks the distributed trace and sees a timeout on the external weather API call
5. Reports back: *"The NWS API is timing out for zone PAZ071. The retry policy is firing but the upstream service is slow. Consider increasing the timeout or adding a circuit breaker."*

#### Scenario 2: Performance Investigation

You ask: *"How is my Redis cache performing?"*

The agent:
1. Checks the `cache_hits_total` and `cache_misses_total` metrics
2. Queries Redis Insight via the dashboard endpoint
3. Reports: *"Cache hit rate is 73%. The zones endpoint has a 100% hit rate after the first request, but forecast requests show frequent misses because the 15-minute TTL is expiring."*

#### Scenario 3: System-Wide Health Check

You ask: *"Is everything healthy?"*

The agent:
1. Lists all resources and their health status from the dashboard
2. Checks the `/health` endpoints for both `api` and `myweatherhub`
3. Verifies the PostgreSQL and Redis containers are running
4. Reports: *"All 4 resources are healthy. PostgreSQL has been up for 2 hours. Redis has 847 keys. The API has served 234 requests with a 4.2% error rate (intentional test errors)."*

### Setting Up Agentic Development

If you haven't already set up MCP in Module 6:

```bash
# Initialize MCP for your AI tools
aspire mcp init

# Start your application
aspire run
```

Then open your AI assistant and start asking questions about your running system!

### The Bigger Picture

The combination of:
- **Microsoft Foundry** (this module) — AI as an application *feature*
- **Aspire MCP** ([Module #6](../Lesson-06-Telemetry/README.md)) — AI as a development *tool*
- **Custom Commands** ([Module #12](../Lesson-12-Custom-Commands/README.md)) — Scriptable dashboard operations the agent can invoke

...creates a powerful feedback loop where your AI assistant understands both your code *and* your running infrastructure.

### Learn More

- [Aspire Agentic Development Blog Post](https://devblogs.microsoft.com/aspire/aspire-13-1-holiday-gift/)
- [MCP for AI Coding Agents Deep Dive](https://dev.to/chris_ayers/aspire-cli-part-3-mcp-for-ai-coding-agents-5d8j)
- [Aspire Roadmap — Agent Features](https://github.com/dotnet/aspire/discussions/13608)

## Congratulations! 🎉

You've successfully integrated Microsoft Foundry with your Aspire application! You now have AI-powered weather background selection that enhances the user experience with intelligent, dynamic visuals.

Throughout this workshop, you've learned how to build, configure, and enhance cloud-native applications using Aspire. You now have the skills to create resilient, observable, and scalable distributed applications with AI capabilities.

**Previous**: [Module #13 - Healthchecks](../Lesson-13-HealthChecks/README.md) | **Next**: [Module #15 - Docker Integration](../Lesson-15-Docker-Integration/README.md)
