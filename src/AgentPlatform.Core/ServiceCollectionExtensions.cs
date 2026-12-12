using System.Net.Http.Headers;
using AgentPlatform.Core.Models;
using AgentPlatform.Core.Running;
using AgentPlatform.Core.Tools;
using AgentPlatform.Core.Tools.JobTech;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace AgentPlatform.Core;

public static class ServiceCollectionExtensions
{
	public static IServiceCollection AddAgentPlatform(
		this IServiceCollection services, IConfiguration config)
	{
		services.Configure<AnthropicOptions>(config.GetSection(AnthropicOptions.SectionName));
		services.Configure<WorkerOptions>(config.GetSection(WorkerOptions.SectionName));

		services.AddHttpClient<IModelClient, AnthropicModelClient>((sp, http) =>
		{
			var options = sp.GetRequiredService<IOptions<AnthropicOptions>>().Value;

			http.BaseAddress = new Uri(options.BaseUrl);
			http.DefaultRequestHeaders.Authorization =
				new AuthenticationHeaderValue("Bearer", options.ApiKey);
			http.DefaultRequestHeaders.Add("anthropic-version", options.ApiVersion);
			http.Timeout = TimeSpan.FromMinutes(2);
		});

		// Öppet API, ingen nyckel. User-Agent är bara hyfs mot en gratis tjänst.
		services.AddHttpClient(JobTechClient.HttpClientName, http =>
		{
			http.BaseAddress = new Uri("https://jobsearch.api.jobtechdev.se/");
			http.DefaultRequestHeaders.Add("User-Agent", "AgentPlatform/0.1 (hobbyprojekt)");
			http.Timeout = TimeSpan.FromSeconds(30);
		});

		services.AddSingleton<JobTechClient>();

		services.AddSingleton<ITool, GetCurrentDateTool>();
		services.AddSingleton<ITool, DaysBetweenTool>();
		services.AddSingleton<ITool, SearchJobsTool>();
		services.AddSingleton<ITool, ReadJobTool>();

		services.AddSingleton<ToolRegistry>();

		services.AddScoped<RunQueue>();
		services.AddScoped<AgentRunner>();

		services.AddHostedService<RunWorker>();

		return services;
	}
}