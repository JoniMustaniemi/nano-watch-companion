namespace NanoWatch.Infrastructure.Storage;

public static class AppPaths
{
    public static string DataRoot =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "NanoWatch");

    public static string ConfigPath => Path.Combine(DataRoot, "config.json");
    public static string RulesPath => Path.Combine(DataRoot, "rules.json");
    public static string EventQueuePath => Path.Combine(DataRoot, "event-queue.jsonl");

    public static void EnsureDataRoot()
    {
        Directory.CreateDirectory(DataRoot);
    }
}