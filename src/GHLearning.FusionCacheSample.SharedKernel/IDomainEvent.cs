namespace GHLearning.FusionCacheSample.SharedKernel;
public interface IDomainEvent
{
	DateTimeOffset OccurredOn { get; }
}
