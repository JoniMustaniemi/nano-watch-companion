using System.Net.Http.Headers;
using System.Text;
using NanoWatch.Domain.Abstractions;
using NanoWatch.Domain.Events;
using NanoWatch.Domain.Models;

namespace NanoWatch.Infrastructure.Ntfy;

public sealed class HttpMatchNtfyNotifier : IMatchNtfyNotifier
{
    private static readonly HttpClient Http = CreateClient();

    public async Task<bool> TrySendMatchAsync(
        AppConfig config,
        WatchMatchEvent match,
        WatchRule rule,
        CancellationToken cancellationToken = default)
    {
        if (NtfyMatchConfiguration.TryGetBlockReason(config, rule, out _))
        {
            return false;
        }

        if (!NtfyMatchConfiguration.TryBuildPublishUri(config, rule, out var uri))
        {
            return false;
        }

        return await PublishAsync(
            uri,
            config,
            NtfyMatchComposer.Title(match),
            NtfyMatchComposer.Body(match),
            cancellationToken).ConfigureAwait(false);
    }

    public async Task SendTestAsync(AppConfig config, CancellationToken cancellationToken = default)
    {
        var probeRule = new WatchRule { NtfyNotify = true };
        if (NtfyMatchConfiguration.TryGetBlockReason(config, probeRule, out var blockReason))
        {
            throw new InvalidOperationException(blockReason);
        }

        if (!NtfyMatchConfiguration.TryBuildPublishUri(config, probeRule, out var uri))
        {
            throw new InvalidOperationException("Set a valid ntfy server URL first, then Save.");
        }

        using var request = BuildRequest(
            uri,
            config,
            NtfyMatchComposer.TestTitle(),
            NtfyMatchComposer.TestBody());
        using var response = await Http.SendAsync(request, cancellationToken).ConfigureAwait(false);
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        var detail = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        var snippet = detail.Length > 200 ? detail[..200] + "…" : detail;
        throw new InvalidOperationException(
            $"ntfy returned {(int)response.StatusCode} {response.ReasonPhrase}: {snippet}");
    }

    private static async Task<bool> PublishAsync(
        Uri uri,
        AppConfig config,
        string title,
        string body,
        CancellationToken cancellationToken)
    {
        using var request = BuildRequest(uri, config, title, body);
        using var response = await Http.SendAsync(request, cancellationToken).ConfigureAwait(false);
        return response.IsSuccessStatusCode;
    }

    private static HttpRequestMessage BuildRequest(Uri uri, AppConfig config, string title, string body)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, uri)
        {
            Content = new StringContent(body, Encoding.UTF8, "text/plain"),
        };
        request.Headers.TryAddWithoutValidation("Title", NtfyHttpHeaders.ToAsciiHeaderValue(title));
        request.Headers.TryAddWithoutValidation("Priority", NtfyMatchConfiguration.ResolvePriority(config));
        if (!string.IsNullOrWhiteSpace(config.MatchNtfyToken))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", config.MatchNtfyToken.Trim());
        }

        return request;
    }

    private static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("NanoWatch/1.0");
        return client;
    }
}