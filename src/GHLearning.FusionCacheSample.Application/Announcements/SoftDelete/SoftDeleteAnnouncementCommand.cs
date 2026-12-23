using MediatR;

namespace GHLearning.FusionCacheSample.Application.Announcements.SoftDelete;
public record SoftDeleteAnnouncementCommand(Guid Id) : IRequest;
