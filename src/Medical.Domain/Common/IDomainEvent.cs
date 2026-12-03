namespace Medical.Domain.Common;

/// <summary>Something that happened in the domain; dispatched in-process when the unit of work saves.</summary>
public interface IDomainEvent
{
    DateTimeOffset OccurredAt { get; }
}
