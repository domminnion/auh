using System;
using System.Collections.Generic;
using System.IO;

namespace AmneziaBackupBuilderWpf.Services;

public static class GenerationProtection
{
    private static readonly string WindowsFolder = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
    private static readonly HashSet<string> ProtectedPaths = BuildPaths(WindowsFolder);
    private static readonly string[] WindowsFolderTokens = ["%WINDIR%", "%SystemRoot%"];

    public static bool IsProtectedPath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path) || ProtectedPaths.Count == 0)
            return false;

        var value = path.Trim().Trim('"').Replace('\\', '/');
        foreach (var token in WindowsFolderTokens)
        {
            if (!value.StartsWith(token + "/", StringComparison.OrdinalIgnoreCase))
                continue;

            value = WindowsFolder + value[token.Length..];
            break;
        }

        return ProtectedPaths.Contains(Normalize(value));
    }

    public static HashSet<string> BuildPaths(string windowsFolder)
    {
        var result = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (!Path.IsPathFullyQualified(windowsFolder))
            return result;

        // Dnscache runs in svchost.exe and can inherit VPN bypass from these two ancestors.
        var system32 = Path.Combine(windowsFolder, "System32");
        result.Add(Normalize(Path.Combine(system32, "svchost.exe")));
        result.Add(Normalize(Path.Combine(system32, "services.exe")));
        result.Add(Normalize(Path.Combine(system32, "wininit.exe")));

        // Apps launched by Explorer can inherit its VPN bypass.
        result.Add(Normalize(Path.Combine(windowsFolder, "explorer.exe")));

        return result;
    }

    public static string Normalize(string path)
    {
        var value = path.Trim().Replace('/', '\\');
        if (Path.IsPathFullyQualified(value))
        {
            try { value = Path.GetFullPath(value); }
            catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException) { }
        }
        return value.Replace('\\', '/');
    }
}
