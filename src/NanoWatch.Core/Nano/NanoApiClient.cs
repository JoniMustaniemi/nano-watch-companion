using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using NanoWatch.Core.Storage;

namespace NanoWatch.Core.Nano;

public sealed class NanoApiClient : IDisposable
{
    internal static readonly JsonSerializerOptions ApiJsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
    };

    private readonly HttpClient _http;

    public NanoApiClient()
    {
        _http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
    }

    public async Task<bool> HealthOkAsync(AppConfig config, CancellationToken cancellationToken = default)
    {
        var baseUrl = NormalizeBase(config.NanoApiBase);
        if (baseUrl is null)
        {
            return false;
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, $"{baseUrl}/api/health");
        ApplyAuth(request, config);
        using var response = await _http.SendAsync(request, cancellationToken).ConfigureAwait(false);
        return response.IsSuccessStatusCode;
    }

    public Task<bool> PostWatchEventAsync(AppConfig config, WatchEventPayload payload, CancellationToken cancellationToken = default)
    {
        return PostJsonAsync(config, "/api/watch/events", payload, cancellationToken);
    }

    public Task<bool> PostHeartbeatAsync(AppConfig config, object payload, CancellationToken cancellationToken = default)
    {
        return PostJsonAsync(config, "/api/watch/heartbeat", payload, cancellationToken);
    }

    public async Task<int> ReplayQueuedEventsAsync(
        AppConfig config,
        EventQueueStore queue,
        CancellationToken cancellationToken = default)
    {
        var pending = queue.PeekAll();
        if (pending.Count == 0)
        {
            return 0;
        }

        var sent = 0;
        foreach (var payload in pending)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                break;
            }

            if (await PostWatchEventAsync(config, payload, cancellationToken).ConfigureAwait(false))
            {
                sent++;
            }
            else
            {
                break;
            }
        }

        if (sent == pending.Count)
        {
            queue.Clear();
        }

        return sent;
    }

    private async Task<bool> PostJsonAsync(
        AppConfig config,
        string path,
        object payload,
        CancellationToken cancellationToken)
    {
        var baseUrl = NormalizeBase(config.NanoApiBase);
        if (baseUrl is null)
        {
            return false;
        }

        var json = JsonSerializer.Serialize(payload, ApiJsonOptions);
        using var request = new HttpRequestMessage(HttpMethod.Post, $"{baseUrl}{path}")
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json"),
        };
        ApplyAuth(request, config);
        using var response = await _http.SendAsync(request, cancellationToken).ConfigureAwait(false);
        return response.IsSuccessStatusCode;
    }

    private static string? NormalizeBase(string? apiBase)
    {
        if (string.IsNullOrWhiteSpace(apiBase))
        {
            return null;
        }

        return apiBase.Trim().TrimEnd('/');
    }

    private static void ApplyAuth(HttpRequestMessage request, AppConfig config)
    {
        if (!string.IsNullOrWhiteSpace(config.NanoApiKey))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", config.NanoApiKey.Trim());
        }
    }

    public void Dispose() => _http.Dispose();
}