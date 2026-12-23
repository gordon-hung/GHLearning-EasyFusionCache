using GHLearning.FusionCacheSample.Domain.Announcements;

namespace GHLearning.FusionCacheSample.ApplicationTests.Announcements;

public class AnnouncementTests
{
	private static readonly DateTime _PublishedAt = new(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);

	private static Announcement CreateDraft()
	{
		var announcement = new Announcement();
		announcement.Create("title", "content", "author");
		announcement.ClearDomainEvents();
		return announcement;
	}

	private static void AssertRaised(Announcement announcement, AnnouncementStatus status)
	{
		var domainEvent = Assert.IsType<AnnouncementCacheDomainEvent>(Assert.Single(announcement.DomainEvents));
		Assert.Equal(announcement.Id, domainEvent.Id);
		Assert.Equal(status, domainEvent.Status);
		Assert.True(domainEvent.OccurredOn <= DateTimeOffset.UtcNow);
	}

	[Fact]
	public void Update_ChangesADraft()
	{
		var announcement = CreateDraft();

		announcement.Update("new title", null!);

		Assert.Equal("new title", announcement.Title);
		Assert.Equal("content", announcement.Content);
		AssertRaised(announcement, AnnouncementStatus.Draft);
	}

	[Fact]
	public void Update_IsRejected_WhenPublished()
	{
		var announcement = CreateDraft();
		announcement.Publish(_PublishedAt);

		Assert.Throws<InvalidOperationException>(() => announcement.Update("new title", "new content"));
		Assert.Equal("title", announcement.Title);
	}

	[Fact]
	public void Publish_MovesADraftToPublished()
	{
		var announcement = CreateDraft();

		announcement.Publish(_PublishedAt, _PublishedAt.AddDays(1));

		Assert.Equal(AnnouncementStatus.Published, announcement.Status);
		Assert.Equal(_PublishedAt, announcement.PublishedAt!.Value.UtcDateTime);
		Assert.Equal(_PublishedAt.AddDays(1), announcement.ExpiresAt!.Value.UtcDateTime);
		AssertRaised(announcement, AnnouncementStatus.Published);
		Assert.Throws<InvalidOperationException>(() => announcement.Publish(_PublishedAt));
	}

	[Fact]
	public void Archive_IsOnlyAllowed_WhenPublished()
	{
		var announcement = CreateDraft();
		Assert.Throws<InvalidOperationException>(announcement.Archive);
		announcement.Publish(_PublishedAt);
		announcement.ClearDomainEvents();

		announcement.Archive();

		Assert.Equal(AnnouncementStatus.Archived, announcement.Status);
		AssertRaised(announcement, AnnouncementStatus.Archived);
	}

	[Fact]
	public void SoftDeleteAndRestore_ToggleTheDeletedFlag()
	{
		var announcement = CreateDraft();

		announcement.SoftDelete();

		Assert.True(announcement.IsDeleted);
		AssertRaised(announcement, AnnouncementStatus.SoftDelete);
		announcement.Restore();
		Assert.False(announcement.IsDeleted);
	}

	[Fact]
	public void PinAndUnpin_ToggleThePinnedFlag()
	{
		var announcement = CreateDraft();

		announcement.Pin();
		Assert.True(announcement.IsPinned);
		announcement.Unpin();
		Assert.False(announcement.IsPinned);
	}

	[Fact]
	public void IsExpired_ComparesWithTheExpiryTime()
	{
		var announcement = CreateDraft();
		Assert.False(announcement.IsExpired(_PublishedAt));
		announcement.Publish(_PublishedAt, _PublishedAt.AddDays(1));

		Assert.False(announcement.IsExpired(_PublishedAt));
		Assert.True(announcement.IsExpired(_PublishedAt.AddDays(1)));
	}
}
