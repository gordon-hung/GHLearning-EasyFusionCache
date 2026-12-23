using MediatR;

namespace GHLearning.FusionCacheSample.Application.Announcements.Publish;
public record PublishAnnouncementCommand(
	Guid Id,
	DateTime PublishedAt,
	DateTime? ExpiresAt = null) : IRequest;