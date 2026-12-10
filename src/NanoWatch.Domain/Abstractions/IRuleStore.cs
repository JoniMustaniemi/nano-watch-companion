using NanoWatch.Domain.Models;

namespace NanoWatch.Domain.Abstractions;

public interface IRuleStore
{
    IReadOnlyList<WatchRule> Load();
    void Save(IEnumerable<WatchRule> rules);
}