using MediatR;

namespace GHLearning.FusionCacheSample.Application.Announcements.Archive;
public record ArchiveAnnouncementCommand(Guid Id) : IRequest;