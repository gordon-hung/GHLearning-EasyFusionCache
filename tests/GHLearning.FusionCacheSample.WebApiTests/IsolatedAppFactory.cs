using GHLearning.FusionCacheSample.Infrastructure.Announcements.Tables;
using GHLearning.FusionCacheSample.WebApi.Controllers;
using MassTransit;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using MongoDB.Driver;
using ZiggyCreatures.Caching.Fusion;

namespace GHLearning.FusionCacheSample.WebApiTests;

/// <summary>
/// Hosts the real startup pipeline in memory. Addresses point at unresolvable hosts and everything that would leave
/// the process is replaced or removed.
/// </summary>
public sealed class IsolatedAppFactory(
	IMongoCollection<AnnouncementsTable> collection,
	IPublishEndpoint publishEndpoint) : WebApplicationFactory<AnnouncementsController>
{
	protected override void ConfigureWebHost(IWebHostBuilder builder)
		=> builder
			.UseEnvironment("Development")
			.UseSetting("OtlpEndpointUrl", "http://otlp.invalid:4317/")
			.UseSetting("ConnectionStrings:Redis", "redis.invalid:6379,abortConnect=false")
			.UseSetting("ConnectionStrings:RabbitMQ", "amqp://rabbitmq.invalid:5672")
			.UseSetting("MongoOptions:ConnectionString", "mongodb://mongodb.invalid:27017")
			.ConfigureTestServices(services =>
			{
				// Background services that would open connections: MassTransit and the OpenTelemetry exporters.
				foreach (var descriptor in services
					.Where(x => x.ServiceType == typeof(IHostedService) && (x.ImplementationType ?? x.ImplementationFactory?.Method.DeclaringType)?.Assembly.GetName().Name is { } name && (name.StartsWith("OpenTelemetry", StringComparison.Ordinal) || name.StartsWith("MassTransit", StringComparison.Ordinal)))
					.ToArray())
				{
					services.Remove(descriptor);
				}

				// Memory only: no Redis cache or backplane behind it.
				services.AddSingleton<IFusionCache>(new FusionCache(new FusionCacheOptions()));
				services.AddSingleton(collection);
				services.AddSingleton(publishEndpoint);
			});
}
