using MediatR;

namespace GHLearning.FusionCacheSample.Application.Announcements.Get;
public record GetAnnouncementByIdQuery(Guid Id) : IRequest<AnnouncementDto?>;
