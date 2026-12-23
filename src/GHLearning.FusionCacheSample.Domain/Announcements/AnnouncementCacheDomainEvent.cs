using GHLearning.FusionCacheSample.SharedKernel;

namespace GHLearning.FusionCacheSample.Domain.Announcements;
public record AnnouncementCacheDomainEvent(Guid Id, AnnouncementStatus Status) : IDomainEvent
{
	public DateTimeOffset OccurredOn => DateTimeOffset.UtcNow;
}
