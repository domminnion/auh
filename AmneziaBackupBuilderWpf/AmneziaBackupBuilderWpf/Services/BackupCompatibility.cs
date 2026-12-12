using System.Text.Json.Nodes;

namespace AmneziaBackupBuilderWpf.Services;

internal static class BackupCompatibility
{
    // Older backups may not store a platform. Amnezia compares an explicit platform exactly.
    public static bool IsWindowsOrLegacyBackup(JsonObject backup) =>
        !backup.TryGetPropertyValue("AppPlatform", out var platform) ||
        platform is JsonValue value &&
        value.TryGetValue<string>(out var name) &&
        name == "Windows";
}
