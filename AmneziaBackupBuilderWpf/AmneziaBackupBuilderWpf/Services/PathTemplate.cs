using System;
using System.Collections.Generic;
using System.IO;

namespace AmneziaBackupBuilderWpf.Services
{
    /// <summary>
    /// Converts absolute paths <-> template placeholders.
    /// Goal: portable templates across different Windows machines/users.
    /// </summary>
    public static class PathTemplate
    {
        // Ordered: most specific first
        private static readonly (string Token, Func<string> Value)[] Map =
        {
            ("%LOCALAPPDATA%", () => Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)),
            ("%APPDATA%",      () => Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData)),
            ("%USERPROFILE%",  () => Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)),
            ("%PROGRAMFILES%", () => Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles)),
            ("%PROGRAMFILES(X86)%", () => Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86)),
            ("%WINDIR%",       () => Environment.GetFolderPath(Environment.SpecialFolder.Windows)),
        };

        public static string ToTemplate(string path)
        {
            var p = NormalizePath(path);
            if (p.Length == 0) return "";

            foreach (var (token, getVal) in Map)
            {
                var baseDir = NormalizePath(getVal());
                if (baseDir.Length == 0) continue;

                if (StartsWithDir(p, baseDir))
                {
                    var tail = p.Substring(baseDir.Length).TrimStart('\\');
                    return token + "\\" + tail;
                }
            }

            // fallback: keep absolute
            return p;
        }

        public static string ExpandTemplate(string templatePath)
        {
            var p = NormalizePath(templatePath);
            if (p.Length == 0) return "";

            foreach (var (token, getVal) in Map)
            {
                if (p.StartsWith(token, StringComparison.OrdinalIgnoreCase))
                {
                    var baseDir = NormalizePath(getVal());
                    var tail = p.Substring(token.Length).TrimStart('\\');
                    if (baseDir.Length == 0) return p;

                    return Path.Combine(baseDir, tail);
                }
            }

            // If user wrote %SOMETHING% manually – try Environment.ExpandEnvironmentVariables
            if (p.Contains('%'))
            {
                try
                {
                    var expanded = Environment.ExpandEnvironmentVariables(p);
                    var n = NormalizePath(expanded);
                    if (!string.Equals(n, p, StringComparison.OrdinalIgnoreCase))
                        return n;
                }
                catch { }
            }

            return p;
        }

        public static string NormalizePath(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return "";

            var p = path.Trim().Trim('"')
                .Replace('/', '\\');

            while (p.Contains("\\\\"))
                p = p.Replace("\\\\", "\\");

            // remove BOM/zero-width
            p = p.TrimStart('\uFEFF', '\u200B');

            return p;
        }

        private static bool StartsWithDir(string full, string dir)
        {
            // Compare with trailing separator tolerance
            full = NormalizePath(full);
            dir = NormalizePath(dir);

            if (dir.Length == 0) return false;

            if (string.Equals(full, dir, StringComparison.OrdinalIgnoreCase))
                return true;

            if (!dir.EndsWith("\\", StringComparison.OrdinalIgnoreCase))
                dir += "\\";

            return full.StartsWith(dir, StringComparison.OrdinalIgnoreCase);
        }

        public static string ToForwardSlash(string p) => (p ?? "").Replace('\\', '/');
    }
}
