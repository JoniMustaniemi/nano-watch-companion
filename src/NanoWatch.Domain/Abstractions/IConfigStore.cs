using NanoWatch.Domain.Models;

namespace NanoWatch.Domain.Abstractions;

public interface IConfigStore
{
    AppConfig Load();
    void Save(AppConfig config);
}