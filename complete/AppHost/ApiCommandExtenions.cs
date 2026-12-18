using Aspire.Hosting.Dotnet;

namespace Aspire.Hosting;

public static class ApiCommandExtenions
{

	public static IResourceBuilder<DotnetProjectResource> WithApiCacheInvalidation(
			this IResourceBuilder<DotnetProjectResource> builder,
			IResourceBuilder<ParameterResource> invalidationKey)
	{

		builder.WithEnvironment("ApiCacheInvalidationKey", invalidationKey)
			.WithHttpCommand(
				path: "/cache/invalidate",
				displayName: "Invalidate Cache",
				commandOptions: new HttpCommandOptions
				{
					Description = "Invalidates the API cache by removing all output cache.",
					PrepareRequest = async (context) =>
					{
						var key = await invalidationKey.Resource.GetValueAsync(context.CancellationToken);
						context.Request.Headers.Add("X-CacheInvalidation-Key",
							$"Key: {key}");
					},
					Method = HttpMethod.Post,
					IconName = "DocumentLightning",
					IconVariant = IconVariant.Filled,
					ConfirmationMessage = "Are you sure you want to invalidate the API cache?",
				});

		return builder;
	}

}