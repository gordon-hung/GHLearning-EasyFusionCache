using MediatR;

namespace GHLearning.FusionCacheSample.Application.Announcements.Create;
public record CreateAnnouncementCommand(string Title, string Content, string CreatedBy)
	: IRequest<Guid>;
