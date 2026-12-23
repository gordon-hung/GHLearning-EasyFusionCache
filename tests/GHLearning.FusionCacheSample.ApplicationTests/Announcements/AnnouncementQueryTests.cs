using System.Diagnostics;
using GHLearning.FusionCacheSample.Application.Announcements.Get;
using GHLearning.FusionCacheSample.Application.Announcements.Query;
using GHLearning.FusionCacheSample.Application.DependencyInjection;
using GHLearning.FusionCacheSample.Domain.Announcements;
using GHLearning.FusionCacheSample.SharedKernel;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;

namespace GHLearning.FusionCacheSample.ApplicationTests.Announcements;

/// <summary>
/// Sends the queries through the registered MediatR pipeline with a substitute cache.
/// </summary>
public sealed class AnnouncementQueryTests : IDisposable
{
	private static readonly DateTimeOffset _Now = new(2026, 1, 2, 3, 4, 5, TimeSpan.Zero);

	private readonly IAnnouncementCache _cache = Substitute.For<IAnnouncementCache>();
	private readonly ActivitySource _activitySource = new($"{nameof(AnnouncementQueryTests)}.{Guid.NewGuid()}");
	private readonly ServiceProvider _provider;
	private readonly IMediator _mediator;

	public AnnouncementQueryTests()
	{
		_provider = new ServiceCollection()
			.AddLogging()
			.AddSingleton(_activitySource)
			.AddSingleton(_cache)
			.AddSingleton(Substitute.For<IAnnouncementRepository>())
			.AddSingleton(Substitute.For<IDomainEventDispatcher>())
			.AddApplication()
			.BuildServiceProvider();
		_mediator = _provider.GetRequiredService<IMediator>();
	}

	public void Dispose()
	{
		_provider.Dispose();
		_activitySource.Dispose();
	}

	private void Store(params Announcement[] announcements)
		=> _cache.GetAsync(Arg.Any<CancellationToken>()).Returns(announcements.ToAsyncEnumerable());

	private static Announcement Create(string title, AnnouncementStatus status = AnnouncementStatus.Published, int day = 0, bool pinned = false, string content = "content") => new()
	{
		Id = Guid.NewGuid(),
		Title = title,
		Content = content,
		CreatedBy = "author",
		CreatedAt = _Now,
		PublishedAt = _Now.AddDays(day),
		ExpiresAt = _Now.AddDays(30),
		Status = status,
		IsPinned = pinned
	};

	[Fact]
	public async Task GetById_MapsTheCachedAnnouncement()
	{
		var announcement = Create("wanted", pinned: true);
		Store(Create("other"), announcement);

		var actual = await _mediator.Send(new GetAnnouncementByIdQuery(announcement.Id));

		Assert.NotNull(actual);
		Assert.Equal(announcement.Id, actual.Id);
		Assert.Equal("wanted", actual.Title);
		Assert.Equal("content", actual.Content);
		Assert.Equal("author", actual.CreatedBy);
		Assert.Equal(announcement.CreatedAt, actual.CreatedAt);
		Assert.Equal(announcement.PublishedAt, actual.PublishedAt);
		Assert.Equal(announcement.ExpiresAt, actual.ExpiresAt);
		Assert.Equal("Published", actual.Status);
		Assert.True(actual.IsPinned);
	}

	[Fact]
	public async Task GetById_ReturnsNull_WhenItIsNotCached()
	{
		Store(Create("other"));

		Assert.Null(await _mediator.Send(new GetAnnouncementByIdQuery(Guid.NewGuid())));
	}

	[Fact]
	public async Task Query_FiltersByStatusAndPutsPinnedThenNewestFirst()
	{
		Store(
			Create("old", day: 1),
			Create("draft", AnnouncementStatus.Draft, day: 9),
			Create("new", day: 2),
			Create("pinned", day: 0, pinned: true));

		var (items, total) = await _mediator.Send(new QueryAnnouncementsQuery(AnnouncementStatus.Published));

		Assert.Equal(3, total);
		Assert.Equal(["pinned", "new", "old"], items.Select(x => x.Title));
	}

	[Fact]
	public async Task Query_SearchesTitleAndContent()
	{
		Store(Create("keyword in title", day: 2), Create("title", content: "a keyword", day: 1), Create("title"));

		var (items, total) = await _mediator.Send(new QueryAnnouncementsQuery(AnnouncementStatus.Published, Search: "keyword"));

		Assert.Equal(2, total);
		Assert.Equal(["keyword in title", "title"], items.Select(x => x.Title));
	}

	[Fact]
	public async Task Query_ReturnsTheRequestedPageWithTheFullTotal()
	{
		Store([.. Enumerable.Range(1, 5).Select(day => Create($"day {day}", day: day))]);

		var (items, total) = await _mediator.Send(new QueryAnnouncementsQuery(AnnouncementStatus.Published, Page: 2, PageSize: 2));

		Assert.Equal(5, total);
		Assert.Equal(["day 3", "day 2"], items.Select(x => x.Title));
	}

	[Fact]
	public async Task Send_TagsTheActivityWithTheRequest()
	{
		var activities = new List<Activity>();
		using var listener = new ActivityListener
		{
			ShouldListenTo = source => source.Name == _activitySource.Name,
			Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllData,
			ActivityStopped = activities.Add
		};
		ActivitySource.AddActivityListener(listener);
		Store();

		await _mediator.Send(new GetAnnouncementByIdQuery(Guid.NewGuid()));

		var activity = Assert.Single(activities);
		Assert.Equal(nameof(GetAnnouncementByIdQuery), activity.GetTagItem("mediatr.request.name"));
		Assert.Equal(typeof(GetAnnouncementByIdQuery).Namespace, activity.GetTagItem("mediatr.request.namespace"));
	}
}
