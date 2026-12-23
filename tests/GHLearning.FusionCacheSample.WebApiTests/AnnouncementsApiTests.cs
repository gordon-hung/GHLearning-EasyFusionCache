using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using CorrelationId;
using GHLearning.FusionCacheSample.Domain.Announcements;
using GHLearning.FusionCacheSample.Infrastructure;
using GHLearning.FusionCacheSample.Infrastructure.Announcements.Tables;
using MassTransit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Driver;
using NSubstitute;

namespace GHLearning.FusionCacheSample.WebApiTests;

/// <summary>
/// Calls the API over HTTP. The MongoDB collection and the publish endpoint are substitutes and the cache is memory only.
/// </summary>
public sealed class AnnouncementsApiTests : IDisposable
{
	private readonly List<AnnouncementsTable> _stored = [];
	private readonly IMongoCollection<AnnouncementsTable> _collection = Substitute.For<IMongoCollection<AnnouncementsTable>>();
	private readonly IPublishEndpoint _publishEndpoint = Substitute.For<IPublishEndpoint>();
	private readonly IsolatedAppFactory _factory;
	private readonly HttpClient _client;

	public AnnouncementsApiTests()
	{
		_collection
			.FindAsync(Arg.Any<FilterDefinition<AnnouncementsTable>>(), Arg.Any<FindOptions<AnnouncementsTable, AnnouncementsTable>>(), Arg.Any<CancellationToken>())
			.Returns(call => CreateCursor(Find(call.Arg<FilterDefinition<AnnouncementsTable>>())));
		_factory = new IsolatedAppFactory(_collection, _publishEndpoint);
		_client = _factory.CreateClient();
	}

	public void Dispose()
	{
		_client.Dispose();
		_factory.Dispose();
	}

	/// <summary>
	/// Applies the equality filters the repository builds.
	/// </summary>
	private AnnouncementsTable[] Find(FilterDefinition<AnnouncementsTable> filter)
	{
		var conditions = Render(filter);
		return [.. _stored.Where(x => conditions.All(condition => x.ToBsonDocument()[condition.Name] == condition.Value))];
	}

	private static BsonDocument Render(FilterDefinition<AnnouncementsTable> filter)
		=> filter.Render(new RenderArgs<AnnouncementsTable>(BsonSerializer.LookupSerializer<AnnouncementsTable>(), BsonSerializer.SerializerRegistry));

	private static IAsyncCursor<AnnouncementsTable> CreateCursor(AnnouncementsTable[] tables)
	{
		var cursor = Substitute.For<IAsyncCursor<AnnouncementsTable>>();
		cursor.Current.Returns(tables);
		cursor.MoveNextAsync(Arg.Any<CancellationToken>()).Returns(true, false);
		cursor.MoveNext(Arg.Any<CancellationToken>()).Returns(true, false);
		return cursor;
	}

	private AnnouncementsTable Store(AnnouncementStatus status, string title = "title")
	{
		var table = new AnnouncementsTable
		{
			Id = Guid.NewGuid(),
			Title = title,
			Content = "content",
			CreatedBy = "author",
			CreatedAt = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc),
			Status = status
		};
		_stored.Add(table);
		return table;
	}

	private Task AssertPublishedAsync(Guid id, AnnouncementStatus status)
		=> _publishEndpoint.Received(1).Publish(
			Arg.Is<AnnouncementCacheDomainEvent>(x => x.Id == id && x.Status == status),
			Arg.Any<CancellationToken>());

	[Fact]
	public async Task Create_InsertsTheAnnouncementAndPublishesTheCacheEvent()
	{
		using var response = await _client.PostAsJsonAsync("/api/announcements", new { Title = "title", Content = "content", CreatedBy = "author" });

		Assert.Equal(HttpStatusCode.Created, response.StatusCode);
		var id = (await response.Content.ReadFromJsonAsync<JsonObject>())!["id"]!.GetValue<Guid>();
		await _collection.Received(1).InsertOneAsync(
			Arg.Is<AnnouncementsTable>(x => x.Id == id && x.Title == "title" && x.Content == "content" && x.CreatedBy == "author" && x.Status == AnnouncementStatus.Draft),
			Arg.Any<InsertOneOptions>(),
			Arg.Any<CancellationToken>());
		await AssertPublishedAsync(id, AnnouncementStatus.Draft);
	}

	[Fact]
	public async Task Publish_ReplacesTheDraft()
	{
		var table = Store(AnnouncementStatus.Draft);

		using var response = await _client.PostAsJsonAsync(
			$"/api/announcements/{table.Id}/publish",
			new { PublishedAt = new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc), ExpiresAt = (DateTime?)null });

		Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
		await _collection.Received(1).ReplaceOneAsync(
			Arg.Is<FilterDefinition<AnnouncementsTable>>(x => Render(x)["_id"] == table.Id.ToString()),
			Arg.Is<AnnouncementsTable>(x => x.Status == AnnouncementStatus.Published && x.PublishedAt != null),
			Arg.Is<ReplaceOptions>(x => !x.IsUpsert),
			Arg.Any<CancellationToken>());
		await AssertPublishedAsync(table.Id, AnnouncementStatus.Published);
	}

	[Fact]
	public async Task Archive_ReplacesThePublishedAnnouncement()
	{
		var table = Store(AnnouncementStatus.Published);

		using var response = await _client.PostAsync($"/api/announcements/{table.Id}/archive", JsonContent.Create(new { }));

		Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
		await AssertPublishedAsync(table.Id, AnnouncementStatus.Archived);
	}

	[Fact]
	public async Task Delete_OnlyMarksTheAnnouncement()
	{
		var table = Store(AnnouncementStatus.Published);

		using var response = await _client.DeleteAsync($"/api/announcements/{table.Id}");

		Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
		await _collection.Received(1).UpdateOneAsync(
			Arg.Is<FilterDefinition<AnnouncementsTable>>(x => Render(x)["_id"] == table.Id.ToString()),
			Arg.Any<UpdateDefinition<AnnouncementsTable>>(),
			Arg.Any<UpdateOptions>(),
			Arg.Any<CancellationToken>());
		await AssertPublishedAsync(table.Id, AnnouncementStatus.SoftDelete);
	}

	[Fact]
	public async Task Reads_AreServedFromTheCacheUntilItIsRefreshed()
	{
		var table = Store(AnnouncementStatus.Published, "first");
		Store(AnnouncementStatus.Draft, "draft");

		var page = await _client.GetFromJsonAsync<JsonObject>("/api/announcements?status=Published");
		var item = await _client.GetFromJsonAsync<JsonObject>($"/api/announcements/{table.Id}");
		var added = Store(AnnouncementStatus.Published, "second");
		using var beforeRefresh = await _client.GetAsync($"/api/announcements/{added.Id}");
		using (var scope = _factory.Services.CreateScope())
		{
			await scope.ServiceProvider.GetRequiredService<IAnnouncementCache>().SetAsync();
		}

		using var afterRefresh = await _client.GetAsync($"/api/announcements/{added.Id}");

		Assert.Equal(1, page!["total"]!.GetValue<int>());
		Assert.Equal("first", item!["title"]!.GetValue<string>());
		Assert.Equal(HttpStatusCode.NotFound, beforeRefresh.StatusCode);
		Assert.Equal(HttpStatusCode.OK, afterRefresh.StatusCode);
	}

	[Fact]
	public async Task RepositoryDelete_RemovesTheDocument()
	{
		var id = Guid.NewGuid();

		await _factory.Services.GetRequiredService<IAnnouncementRepository>().DeleteAsync(id);

		await _collection.Received(1).DeleteOneAsync(
			Arg.Is<FilterDefinition<AnnouncementsTable>>(x => Render(x)["_id"] == id.ToString()),
			Arg.Any<CancellationToken>());
	}

	[Fact]
	public async Task Live_IsHealthyAndEchoesTheCorrelationId()
	{
		using var request = new HttpRequestMessage(HttpMethod.Get, "/live");
		request.Headers.Add(CorrelationIdOptions.DefaultHeader, "correlation");

		using var response = await _client.SendAsync(request);

		Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
		Assert.Equal("correlation", Assert.Single(response.Headers.GetValues(CorrelationIdOptions.DefaultHeader)));
	}

	[Fact]
	public async Task OpenApi_DescribesTheEndpoints()
		=> Assert.Contains("/api/announcements/{id}/publish", await _client.GetStringAsync("/openapi/v1.json"), StringComparison.OrdinalIgnoreCase);

	[Fact]
	public void MongoSettings_AllBindToTheOptions()
	{
		var settings = _factory.Services.GetRequiredService<IConfiguration>().GetSection(nameof(MongoOptions));
		var options = _factory.Services.GetRequiredService<IOptions<MongoOptions>>().Value;

		// A misspelled key would silently leave the default in place.
		Assert.All(settings.GetChildren(), setting => Assert.NotNull(typeof(MongoOptions).GetProperty(setting.Key)));
		Assert.Equal(settings["Database"], options.Database);
	}
}
