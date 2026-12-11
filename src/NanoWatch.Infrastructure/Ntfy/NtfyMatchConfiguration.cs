using NanoWatch.Domain.Models;

namespace NanoWatch.Infrastructure.Ntfy;

public static class NtfyMatchConfiguration
{
    private static readonly HashSet<string> ValidPriorities = new(StringComparer.OrdinalIgnoreCase)
    {
        "min", "low", "default", "high", "urgent", "max",
    };

    public static bool TryGetBlockReason(AppConfig config, WatchRule rule, out string reason)
    {
        if (!rule.NtfyNotify)
        {
            reason = "ntfy notify is off for this rule";
            return true;
        }

        if (string.IsNullOrWhiteSpace(ResolveTopic(config, rule)))
        {
            reason = "no topic (set “Ntfy topic” on the rule or default topic in Nano settings)";
            return true;
        }

        if (!TryBuildPublishUri(config, rule, out _))
        {
            reason = "ntfy server URL not set or invalid (Nano settings → Match ntfy)";
            return true;
        }

        reason = "";
        return false;
    }

    public static string? ResolveTopic(AppConfig config, WatchRule rule)
    {
        if (!string.IsNullOrWhiteSpace(rule.NtfyTopic))
        {
            return rule.NtfyTopic.Trim();
        }

        return string.IsNullOrWhiteSpace(config.MatchNtfyTopic)
            ? null
            : config.MatchNtfyTopic.Trim();
    }

    public static bool TryBuildPublishUri(AppConfig config, WatchRule rule, out Uri uri)
    {
        uri = default!;
        var server = NormalizeServer(config.MatchNtfyServerUrl);
        var topic = ResolveTopic(config, rule);
        if (string.IsNullOrEmpty(server) || string.IsNullOrWhiteSpace(topic))
        {
            return false;
        }

        if (!TryParseServerBaseUri(server, out var baseUri))
        {
            return false;
        }

        var topicPath = topic.Trim().TrimStart('/');
        var path = baseUri.AbsolutePath.TrimEnd('/');
        foreach (var segment in topicPath.Split('/', StringSplitOptions.RemoveEmptyEntries))
        {
            path += "/" + Uri.EscapeDataString(segment);
        }

        uri = new UriBuilder(baseUri.Scheme, baseUri.Host, baseUri.Port, path).Uri;
        return true;
    }

    public static bool TryBuildPublishUri(AppConfig config, out Uri uri)
    {
        var topic = string.IsNullOrWhiteSpace(config.MatchNtfyTopic)
            ? null
            : config.MatchNtfyTopic.Trim();
        if (string.IsNullOrEmpty(topic))
        {
            uri = default!;
            return false;
        }

        return TryBuildPublishUri(
            config,
            new WatchRule { NtfyNotify = true, NtfyTopic = topic },
            out uri);
    }

    public static string ResolvePriority(AppConfig config)
    {
        var p = config.MatchNtfyPriority?.Trim();
        if (string.IsNullOrEmpty(p) || !ValidPriorities.Contains(p))
        {
            return "high";
        }

        return p.ToLowerInvariant();
    }

    internal static string? NormalizeServer(string? serverUrl)
    {
        if (string.IsNullOrWhiteSpace(serverUrl))
        {
            return null;
        }

        return serverUrl.Trim().TrimEnd('/');
    }

    private static bool TryParseServerBaseUri(string server, out Uri baseUri)
    {
        baseUri = default!;
        if (!Uri.TryCreate(server, UriKind.Absolute, out var parsed))
        {
            return false;
        }

        if (parsed.Scheme != Uri.UriSchemeHttp && parsed.Scheme != Uri.UriSchemeHttps)
        {
            return false;
        }

        if (!string.IsNullOrEmpty(parsed.UserInfo))
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(parsed.Host))
        {
            return false;
        }

        baseUri = parsed;
        return true;
    }
}