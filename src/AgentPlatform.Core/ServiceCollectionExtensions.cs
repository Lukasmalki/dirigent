using System.Net.Http.Headers;
using AgentPlatform.Core.Models;
using AgentPlatform.Core.Running;
using AgentPlatform.Core.Tools;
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

		services.AddHttpClient<IModelClient, AnthropicModelClient>((sp, http) =>
		{
			var options = sp.GetRequiredService<IOptions<AnthropicOptions>>().Value;

			http.BaseAddress = new Uri(options.BaseUrl);
			http.DefaultRequestHeaders.Authorization =
				new AuthenticationHeaderValue("Bearer", options.ApiKey);
			http.DefaultRequestHeaders.Add("anthropic-version", options.ApiVersion);
			http.Timeout = TimeSpan.FromMinutes(2);
		});

		// Varje nytt verktyg behöver bara en rad här
		services.AddSingleton<ITool, GetCurrentDateTool>();
		services.AddSingleton<ITool, DaysBetweenTool>();

		services.AddSingleton<ToolRegistry>();
		services.AddScoped<AgentRunner>();

		return services;
	}
}