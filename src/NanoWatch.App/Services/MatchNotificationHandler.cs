using System.Windows.Forms;
using NanoWatch.Application.Nano;
using NanoWatch.App.Hosting;
using NanoWatch.Domain.Abstractions;
using NanoWatch.Domain.Events;
using NanoWatch.Domain.Models;
using NanoWatch.Infrastructure.Email;

namespace NanoWatch.App.Services;

public sealed class MatchNotificationHandler
{
    private readonly IRuleStore _ruleStore;
    private readonly IConfigStore _configStore;
    private readonly IWatchEventPublisher _publisher;
    private readonly IMatchEmailNotifier _emailNotifier;
    private readonly IWatchDiagnostics _diagnostics;
    private readonly WatchAppState _appState;

    public MatchNotificationHandler(
        IRuleStore ruleStore,
        IConfigStore configStore,
        IWatchEventPublisher publisher,
        IMatchEmailNotifier emailNotifier,
        IWatchDiagnostics diagnostics,
        WatchAppState appState)
    {
        _ruleStore = ruleStore;
        _configStore = configStore;
        _publisher = publisher;
        _emailNotifier = emailNotifier;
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
                try
                {
                    if (MatchEmailConfiguration.TryGetBlockReason(config, rule, out var blockReason))
                    {
                        _diagnostics.Log($"Email skipped · {rule.Name}: {blockReason}");
                    }
                    else
                    {
                        var sent = await _emailNotifier.TrySendMatchAsync(config, match, rule).ConfigureAwait(false);
                        if (sent)
                        {
                            var to = MatchEmailConfiguration.ResolveRecipient(config, rule);
                            _diagnostics.Log($"Email sent · {rule.Name} → {to}");
                        }
                        else
                        {
                            _diagnostics.Log($"Email not sent · {rule.Name}");
                        }
                    }
                }
                catch (Exception ex)
                {
                    _diagnostics.Log($"Email failed · {rule.Name}: {ex.Message}");
                }
            }
        });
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