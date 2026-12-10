using System.Text.Json;
using NanoWatch.Core.Storage;

namespace NanoWatch.Core.Nano;

public sealed class EventQueueStore
{
    private const int MaxQueued = 100;
    private static readonly JsonSerializerOptions JsonOptions = NanoApiClient.ApiJsonOptions;
    private readonly object _gate = new();

    public void Enqueue(WatchEventPayload payload)
    {
        lock (_gate)
        {
            AppPaths.EnsureDataRoot();
            var lines = File.Exists(AppPaths.EventQueuePath)
                ? File.ReadAllLines(AppPaths.EventQueuePath).ToList()
                : new List<string>();
            lines.Add(JsonSerializer.Serialize(payload, JsonOptions));
            if (lines.Count > MaxQueued)
            {
                lines = lines.Skip(lines.Count - MaxQueued).ToList();
            }

            File.WriteAllLines(AppPaths.EventQueuePath, lines);
        }
    }

    public IReadOnlyList<WatchEventPayload> PeekAll()
    {
        lock (_gate)
        {
            if (!File.Exists(AppPaths.EventQueuePath))
            {
                return Array.Empty<WatchEventPayload>();
            }

            return File.ReadAllLines(AppPaths.EventQueuePath)
                .Select(line =>
                {
                    try
                    {
                        return JsonSerializer.Deserialize<WatchEventPayload>(line, JsonOptions);
                    }
                    catch
                    {
                        return null;
                    }
                })
                .Where(p => p is not null)
                .Cast<WatchEventPayload>()
                .ToList();
        }
    }

    public void Clear()
    {
        lock (_gate)
        {
            if (File.Exists(AppPaths.EventQueuePath))
            {
                File.Delete(AppPaths.EventQueuePath);
            }
        }
    }
}