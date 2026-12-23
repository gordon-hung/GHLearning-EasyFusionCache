using GHLearning.FusionCacheSample.Application.Announcements.CacheEvent;
using GHLearning.FusionCacheSample.Application.Announcements.Publish;
using GHLearning.FusionCacheSample.Application.Announcements.SoftDelete;
using GHLearning.FusionCacheSample.Domain.Announcements;
using GHLearning.FusionCacheSample.SharedKernel;
using MassTransit;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace GHLearning.FusionCacheSample.ApplicationTests.Announcements;

public class AnnouncementCommandHandlerTests
{
	private readonly IAnnouncementRepository _repository = Substitute.For<IAnnouncementRepository>();
	private readonly IDomainEventDispatcher _dispatcher = Substitute.For<IDomainEventDispatcher>();

	private Announcement StoreDraft()
	{
		var announcement = new Announcement();
		announcement.Create("title", "content", "author");
		_repository.GetByIdAsync(announcement.Id, Arg.Any<CancellationToken>()).Returns(announcement);
		return announcement;
	}

	[Fact]
	public async Task Publish_UpdatesTheAnnouncementAndDispatchesItsEvents()
	{
		var announcement = StoreDraft();
		var publishedAt = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);

		await new PublishAnnouncementHandler(_repository, _dispatcher)
			.Handle(new PublishAnnouncementCommand(announcement.Id, publishedAt, publishedAt.AddDays(1)), CancellationToken.None);

		Assert.Equal(AnnouncementStatus.Published, announcement.Status);
		Assert.Equal(publishedAt, announcement.PublishedAt!.Value.UtcDateTime);
		await _repository.Received(1).UpdateAsync(announcement, Arg.Any<CancellationToken>());
		await _dispatcher.Received(1).DispatchAsync(Arg.Is<IEnumerable<IDomainEvent>>(x => x.SequenceEqual(announcement.DomainEvents)), Arg.Any<CancellationToken>());
	}

	[Fact]
	public async Task Publish_Throws_WhenTheAnnouncementIsMissing()
	{
		_repository.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns((Announcement?)null);

		await Assert.ThrowsAsync<Exception>(() => new PublishAnnouncementHandler(_repository, _dispatcher)
			.Handle(new PublishAnnouncementCommand(Guid.NewGuid(), DateTime.UtcNow), CancellationToken.None));

		Assert.Empty(_dispatcher.ReceivedCalls());
	}

	[Fact]
	public async Task SoftDelete_MarksTheAnnouncementAndDispatchesItsEvents()
	{
		var announcement = StoreDraft();

		await new SoftDeleteAnnouncementHandler(_repository, _dispatcher)
			.Handle(new SoftDeleteAnnouncementCommand(announcement.Id), CancellationToken.None);

		Assert.True(announcement.IsDeleted);
		await _repository.Received(1).SoftDeleteAsync(announcement, Arg.Any<CancellationToken>());
		await _dispatcher.Received(1).DispatchAsync(Arg.Is<IEnumerable<IDomainEvent>>(x => x.SequenceEqual(announcement.DomainEvents)), Arg.Any<CancellationToken>());
	}

	[Fact]
	public async Task SoftDelete_Throws_WhenTheAnnouncementIsMissing()
	{
		_repository.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns((Announcement?)null);

		await Assert.ThrowsAsync<Exception>(() => new SoftDeleteAnnouncementHandler(_repository, _dispatcher)
			.Handle(new SoftDeleteAnnouncementCommand(Guid.NewGuid()), CancellationToken.None));

		Assert.Empty(_dispatcher.ReceivedCalls());
	}

	[Fact]
	public async Task CacheConsumer_RefreshesTheCache()
	{
		var cache = Substitute.For<IAnnouncementCache>();
		var context = Substitute.For<ConsumeContext<AnnouncementCacheDomainEvent>>();
		context.Message.Returns(new AnnouncementCacheDomainEvent(Guid.NewGuid(), AnnouncementStatus.Published));

		await new CacheAnnouncementConsumer(NullLogger<CacheAnnouncementConsumer>.Instance, cache).Consume(context);

		await cache.Received(1).SetAsync(Arg.Any<CancellationToken>());
	}
}
