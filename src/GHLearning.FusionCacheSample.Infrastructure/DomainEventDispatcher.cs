using GHLearning.FusionCacheSample.Domain.Announcements;
using GHLearning.FusionCacheSample.SharedKernel;
using MassTransit;

namespace GHLearning.FusionCacheSample.Infrastructure;
internal class DomainEventDispatcher(
    IPublishEndpoint publish) : IDomainEventDispatcher
{
    public async Task DispatchAsync(IEnumerable<IDomainEvent> events, CancellationToken cancellationToken = default)
    {
        foreach (var domainEvent in events)
        {
            switch (domainEvent)
            {
                case AnnouncementCacheDomainEvent e:
                    await publish.Publish(new AnnouncementCacheDomainEvent(
						Id: e.Id,
						Status: e.Status),
                        cancellationToken)
                        .ConfigureAwait(false);
                    break;
            }
        }
    }
}
