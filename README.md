# Aspire Workshop

Come learn all about [Aspire](https://aspire.dev/), a cloud ready stack for building observable, production ready, distributed applications.​ Aspire can be added to any application regardless of the size and scale to help you build better applications faster.​

The completed solution uses **Aspire 17** and requires the **.NET 10 LTS SDK**.

Aspire streamlines app development with:

- **Orchestration**: Use C# and familiar APIs to model your distributed application without a line of YAML. Easily add popular databases, messaging systems, and cloud services, connect them to your projects, and run locally with a single click.
- **Service Discovery**: Automatic injection of the right connection strings or network configurations and service discovery information to simplify the developer experience.
- **Integrations**: Built-in integrations for common cloud services like databases, queues, and storage. Configured for logging, health checks, telemetry, and more.
- **Dashboard**: See live OpenTelemetry data with no configuration required. Launched by default on run, Aspire's developer dashboard shows logs, environment variables, distributed traces, metrics and more to quickly verify app behavior.
- **Deployment**: Easily produce a manifest of all the configuration your application resources require to run in production. Optionally, quickly and easily deploy to Azure Container Apps or Kubernetes using Aspire-aware tools.
- **So Much More**: Aspire is packed full of features that developers will love and help you be more productive.

Learn more about Aspire with the following resources:

- [Documentation](https://learn.microsoft.com/dotnet/aspire)
- [Microsoft Learn Training Path](https://learn.microsoft.com/training/paths/dotnet-aspire/)
- [Aspire Videos](https://aka.ms/aspire/videos)
- [eShop Reference Sample App](https://github.com/dotnet/eshop)
- [Aspire Samples](https://learn.microsoft.com/samples/browse/?expanded=dotnet&products=dotnet-aspire)
- [Aspire FAQ](https://learn.microsoft.com/dotnet/aspire/reference/aspire-faq)

## Localization

This workshop materials are available in the following languages:

- [English](./README.md)

_these may be out of date due to the quick versioning of Aspire_
- [简体中文](./README.zh-cn.md)
- [한국어](./README.ko.md)
- [日本語](./README.jp.md)
- [Español](./README.es.md)
- [Français](./README.fr.md)
- [Português (PT-BR)](./README.pt-br.md)

You can also watch the Let's Learn Aspire live stream events for the following languages:

- [English](https://www.youtube.com/watch?v=8i3FaHChh20)
- [한국어](https://www.youtube.com/watch?v=rTpNgMaVM6g)
- [日本語](https://www.youtube.com/watch?v=Cm7mqHZJIgc)
- [Español](https://www.youtube.com/watch?v=dd1Mc5bQZSo)
- [Français](https://www.youtube.com/watch?v=jJiqqVPDN4w)
- [Português (PT-BR)](https://www.youtube.com/watch?v=PUCU9ZOOgQ8)
- [Tiếng Việt](https://www.youtube.com/watch?v=48CWnYfTZhk)

## Workshop

This Aspire workshop is part of the [Let's Learn .NET](https://aka.ms/letslearndotnet) series. This workshop is designed to help you learn about Aspire and how to use it to build cloud ready applications.

### Prerequisites

Before starting this workshop, ensure you have:

- [.NET 10 LTS SDK](https://dotnet.microsoft.com/download/dotnet/10.0). See [`global.json`](./global.json) for the minimum SDK version; newer stable .NET 10 SDKs are supported. Run `dotnet --version` from the repository root to verify the selected SDK.
- [Visual Studio 2026](https://visualstudio.microsoft.com/vs/) or [Visual Studio Code](https://code.visualstudio.com/) with the C# extension
- [Aspire CLI](https://aspire.dev/get-started/install-cli/) for lesson steps that use `aspire` commands. It isn't required to build the solutions.
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) (for containerized resources)
	- [Podman](https://podman.io/) will work also

### Workshop Modules

This workshop is broken down into 15 modules (estimated completion time: 4-6 hours):

1. [Setup & Installation](./workshop/Lesson-01-Setup/README.md)
1. [Service Defaults](./workshop/Lesson-02-ServiceDefaults/README.md)
1. [Developer Dashboard & Orchestration](./workshop/Lesson-03-Dashboard-AppHost/README.md)
1. [Service Discovery](./workshop/Lesson-04-ServiceDiscovery/README.md)
1. [Integrations](./workshop/Lesson-05-Integrations/README.md)
1. [Telemetry Module](./workshop/Lesson-06-Telemetry/README.md)
1. [Database Module](./workshop/Lesson-07-Database/README.md)
1. [Integration Testing](./workshop/Lesson-08-Integration-Testing/README.md)
1. [Deployment](./workshop/Lesson-09-Deployment/README.md)
1. [Container Management](./workshop/Lesson-10-Container-Management/README.md)
1. [Azure Integrations](./workshop/Lesson-11-Azure-Integrations/README.md)
1. [Custom Commands](./workshop/Lesson-12-Custom-Commands/README.md)
1. [Health Checks](./workshop/Lesson-13-HealthChecks/README.md)
1. [GitHub Models Integration](./workshop/Lesson-14-GitHub-Models-Integration/README.md)
1. [Docker Integration](./workshop/Lesson-15-Docker-Integration/README.md)

A full [slide deck](./workshop/AspireWorkshop.pptx) is available for this workshop.

### Getting Started

The starting project for this workshop is located in the `start` folder. This project is a simple weather API that uses the National Weather Service API to get weather data and a web frontend to display the weather data powered by Blazor.

To begin the workshop:

1. Navigate to the `start` folder
2. Open the solution file `MyWeatherHub.sln`
3. Follow the instructions in [Module 1: Setup & Installation](./workshop/1-setup.md)

### Aspire 17 completed-solution reference

The `complete/` solution is the Aspire 17 reference implementation:

- Aspire packages and the .NET AppHost integration: `17.0.2`
- Aspire CLI bundle: `17.0.2`
- .NET SDK: .NET 10 LTS, selected by [`global.json`](./global.json)
- AppHost project: plain `Microsoft.NET.Sdk` with `<IsAspireHost>true</IsAspireHost>`
- .NET project resources: `builder.AddDotnetProject("name", "../Path/Project.csproj")`
- Redis integration: `17.0.2`; verified with the `redis:8.10` image
- PostgreSQL integration: `17.0.2`; pinned to the `postgres:17.6` image to preserve the existing data-volume layout

The AppHost pins PostgreSQL to `17.6`, matching the default image used by the previous Aspire 13.1 integration, so upgrading Aspire does not silently switch existing data volumes to PostgreSQL 18's new data-directory layout. `WithDataVolume(isReadOnly: false)` preserves data across normal restarts. To intentionally move to PostgreSQL 18 or later, back up the database and use PostgreSQL's supported major-version migration procedure (such as dump/restore or `pg_upgrade`) into a new volume. Do not remove or recreate the default volume during a routine upgrade; only reset it when explicitly choosing disposable data.

Start the completed app from the repository root:

```powershell
cd complete
aspire run
```

The dashboard and resource endpoints are reported by the Aspire CLI. The API health endpoint and the frontend endpoints can also be accessed through the URLs reported in `aspire describe`.

Build and test commands:

```powershell
cd complete
dotnet build MyWeatherHub.sln
dotnet test IntegrationTests
```

The integration test project is also aligned to Aspire `17.0.2`. Container-backed tests wait for resources to become healthy before issuing HTTP requests and use a temporary PostgreSQL container without attaching the AppHost's persistent data volume. The environment-variable test uses `ExecutionConfigurationBuilder`. Run Docker and stop any existing `aspire run` AppHost before the full test run.

### Aspire 17 compatibility exceptions

- The GitHub Models integration remains on `Aspire.Hosting.GitHub.Models 13.1.0` and is intentionally outside this migration; newer package versions have not been validated here and should be handled by the separate AI integration issue. The Azure AI Inference, Microsoft.Extensions.AI, and OpenAI package lines are also intentionally unchanged.

## Demo data

The data and service used for this tutorial comes from the United States National Weather Service (NWS) at <https://weather.gov>  We are using their OpenAPI specification to query weather forecasts.  The OpenAPI specification is [available online](https://www.weather.gov/documentation/services-web-api).  We are using only 2 methods of this API, and simplified our code to just use those methods instead of creating the entire OpenAPI client for the NWS API.
