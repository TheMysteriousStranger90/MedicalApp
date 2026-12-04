namespace Medical.Domain.Common;

/// <summary>Lets the unit of work collect events from aggregates of any identifier type.</summary>
public interface IHasDomainEvents
{
    IReadOnlyList<IDomainEvent> DomainEvents { get; }

    void ClearDomainEvents();
}
