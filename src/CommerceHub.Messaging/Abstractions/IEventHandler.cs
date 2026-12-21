namespace CommerceHub.Messaging.Abstractions;

public interface IEventHandler<in TEvent>
    where TEvent : class
{
    Task HandleAsync(TEvent integrationEvent, CancellationToken cancellationToken = default);
}