using NanoWatch.Domain.Nano;

namespace NanoWatch.Domain.Abstractions;

public interface IEventQueueStore
{
    void Enqueue(WatchEventPayload payload);
    IReadOnlyList<WatchEventPayload> PeekAll();
    void Clear();
}