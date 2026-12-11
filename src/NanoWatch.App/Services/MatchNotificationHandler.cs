using System.Windows.Forms;
using NanoWatch.Application.Nano;
using NanoWatch.App.Hosting;
using NanoWatch.Domain.Abstractions;
using NanoWatch.Domain.Events;
using NanoWatch.Domain.Models;
using NanoWatch.Infrastructure.Email;
using NanoWatch.Infrastructure.Ntfy;

namespace NanoWatch.App.Services;

public sealed class MatchNotificationHandler
{
    private readonly IRuleStore _ruleStore;
    private readonly IConfigStore _configStore;
    private readonly IWatchEventPublisher _publisher;
    private readonly IMatchEmailNotifier _emailNotifier;
    private readonly IMatchNtfyNotifier _ntfyNotifier;
    private readonly IWatchDiagnostics _diagnostics;
    private readonly WatchAppState _appState;

    public MatchNotificationHandler(
        IRuleStore ruleStore,
        IConfigStore configStore,
        IWatchEventPublisher publisher,
        IMatchEmailNotifier emailNotifier,
        IMatchNtfyNotifier ntfyNotifier,
        IWatchDiagnostics diagnostics,
        WatchAppState appState)
    {
        _ruleStore = ruleStore;
        _configStore = configStore;
        _publisher = publisher;
        _emailNotifier = emailNotifier;
        _ntfyNotifier = ntfyNotifier;
        _diagnostics = diagnostics;
        _appState = appState;
    }

    public void HandleMatch(WatchMatchEvent match, NotifyIcon? tray)
    {
        var config = _configStore.Load();
        _appState.Config = config;
        var rule = _ruleStore.Load().FirstOrDefault(r => r.Id == match.RuleId);
        if (rule is null || !rule.Enabled)
        {
            return;
        }

        var local = config.LocalOnlyMode;

        _ = Task.Run(async () =>
        {
            if (!local && rule.NotifyNano)
            {
                await _publisher.PublishMatchAsync(config, match, rule).ConfigureAwait(false);
            }

            MaybeShowMatchToast(match, rule, tray, local);

            if (rule.EmailNotify)
            {
                await RunNotifyChannelAsync(
                    "Email",
                    rule,
                    () => MatchEmailConfiguration.TryGetBlockReason(config, rule, out var reason) ? reason : null,
                    () => _emailNotifier.TrySendMatchAsync(config, match, rule)).ConfigureAwait(false);
            }

            if (rule.NtfyNotify)
            {
                await RunNotifyChannelAsync(
                    "Ntfy",
                    rule,
                    () => NtfyMatchConfiguration.TryGetBlockReason(config, rule, out var reason) ? reason : null,
                    () => _ntfyNotifier.TrySendMatchAsync(config, match, rule)).ConfigureAwait(false);
            }
        });
    }

    private async Task RunNotifyChannelAsync(
        string channel,
        WatchRule rule,
        Func<string?> getBlockReason,
        Func<Task<bool>> sendAsync)
    {
        try
        {
            var blockReason = getBlockReason();
            if (blockReason is not null)
            {
                _diagnostics.Log($"{channel} skipped · {rule.Name}: {blockReason}");
                return;
            }

            var sent = await sendAsync().ConfigureAwait(false);
            _diagnostics.Log(sent
                ? $"{channel} sent · {rule.Name}"
                : $"{channel} not sent · {rule.Name}");
        }
        catch (Exception ex)
        {
            _diagnostics.Log($"{channel} failed · {rule.Name}: {ex.Message}");
        }
    }

    private void MaybeShowMatchToast(WatchMatchEvent match, WatchRule rule, NotifyIcon? tray, bool local)
    {
        var config = _appState.Config;
        if (!config.ShowMatchToasts || tray is null || !rule.LocalToast)
        {
            return;
        }

        var title = local ? "Nano Watch (local)" : "Nano Watch";
        tray.ShowBalloonTip(4000, title, match.Summary, ToolTipIcon.Info);
    }

    public void ReplayIfNetworkingEnabled()
    {
        if (NanoNetworkingPolicy.IsEnabled(_appState.Config))
        {
            _ = _publisher.ReplayQueuedAsync(_appState.Config);
        }
    }
}