using System.Text.Json;
using NanoWatch.Domain.Models;
using NanoWatch.Infrastructure.Serialization;
using NanoWatch.Infrastructure.Storage;
using Xunit;

namespace NanoWatch.Application.Tests;

public class NtfyTopicSecretsStorageTests
{
    [Fact]
    public void Config_topic_is_encrypted_in_saved_json()
    {
        const string topic = "my-secret-topic-xyz";
        var config = new AppConfig { MatchNtfyTopic = topic };
        NtfyTopicSecrets.ApplyConfigTopicForSave(config);

        var json = JsonSerializer.Serialize(config, NanoJsonOptions.Storage);
        Assert.DoesNotContain(topic, json, StringComparison.Ordinal);
        Assert.Contains("MatchNtfyTopicProtected", json, StringComparison.Ordinal);

        var roundTrip = JsonSerializer.Deserialize<AppConfig>(json, NanoJsonOptions.Storage)!;
        NtfyTopicSecrets.HydrateConfigTopic(roundTrip, json);
        Assert.Equal(topic, roundTrip.MatchNtfyTopic);
    }

    [Fact]
    public void Rule_topic_is_encrypted_in_saved_json()
    {
        const string topic = "rule-only-topic-abc";
        var rule = new WatchRule { NtfyNotify = true, NtfyTopic = topic };
        var stored = NtfyTopicSecrets.ForRuleSave(rule);

        var json = JsonSerializer.Serialize(stored, NanoJsonOptions.Storage);
        Assert.DoesNotContain(topic, json, StringComparison.Ordinal);
        Assert.Contains("NtfyTopicProtected", json, StringComparison.Ordinal);

        var roundTrip = JsonSerializer.Deserialize<WatchRule>(json, NanoJsonOptions.Storage)!;
        NtfyTopicSecrets.HydrateRuleTopic(roundTrip, null);
        Assert.Equal(topic, roundTrip.NtfyTopic);
    }
}