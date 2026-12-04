using MediatR;
using Medical.Domain.Common;

namespace Medical.Application.Abstractions.Messaging;

/// <summary>Carries a domain event through MediatR so the domain stays free of MediatR types.</summary>
public sealed record DomainEventNotification<TEvent>(TEvent DomainEvent) : INotification
    where TEvent : IDomainEvent;
