using System.Reflection;
using GHLearning.FusionCacheSample.Application.Abstractions.Behaviors;
using Microsoft.Extensions.DependencyInjection;

namespace GHLearning.FusionCacheSample.Application.DependencyInjection;
public static class ServiceCollectionExtensions
{
	public static IServiceCollection AddApplication(this IServiceCollection services)
	{
		services.AddMediatR(cfg =>
		{
			cfg.RegisterServicesFromAssembly(Assembly.GetExecutingAssembly());
			cfg.AddOpenBehavior(typeof(HandleTracingPipelineBehavior<,>));
			cfg.AddOpenBehavior(typeof(LoggingBehavior<,>));
		});
		return services;
	}
}