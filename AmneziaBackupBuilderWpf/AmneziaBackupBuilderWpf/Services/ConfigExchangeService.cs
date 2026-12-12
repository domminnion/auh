using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using AmneziaBackupBuilderWpf.Localization;

namespace AmneziaBackupBuilderWpf.Services
{
    public sealed class ConfigExchangeService
    {
        public sealed record TemplateResult(string TemplateJson, int TotalPaths, int MissingOnThisPc);
        public sealed record BuildResult(int TotalPaths, int MissingOnThisPc, int OmittedProtectedPaths);

        private static readonly JsonSerializerOptions JsonOpts = new()
        {
            WriteIndented = true
        };

        private static readonly string[] AppSettings =
        {
            "appsSplitTunnelingEnabled",
            "appsRouteMode"
        };

        private static readonly string[] AdvancedSettings =
        {
            "routeMode",
            "useAmneziaDns",
            "sitesSplitTunnelingEnabled",
            "killSwitchEnabled",
            "strictKillSwitchEnabled"
        };

        private static readonly string[] OtherTemplateSettings =
        {
            "autoStart",
            "startMinimized",
            "appLanguage"
        };

        public TemplateResult CreateTemplateFromBackup(string backupPath, bool normalizePaths)
        {
            var backup = LoadJsonObject(backupPath);
            RequireWindowsBackup(backup);

            // Template root
            var template = new JsonObject();

            // safe: AppPlatform (if present)
            if (backup.TryGetPropertyValue("AppPlatform", out var appPlatform) && appPlatform != null)
                template["AppPlatform"] = DeepCopy(appPlatform);

            // apps list comes from Conf/ExceptApps (top-level key in your backups)
            var exceptApps = backup["Conf/ExceptApps"] as JsonArray ?? new JsonArray();
            var exceptOut = new JsonArray();

            int totalPaths = 0;
            int missing = 0;

            foreach (var n in exceptApps)
            {
                if (n is not JsonObject o) continue;

                var appName = o["appName"]?.GetValue<string>() ?? "";
                var appPath = o["appPath"]?.GetValue<string>() ?? "";
                var packageName = o["packageName"]?.GetValue<string>() ?? "";

                var normPath = normalizePaths ? NormalizeWindowsPath(appPath) : appPath;

                if (!string.IsNullOrWhiteSpace(normPath))
                {
                    totalPaths++;
                    if (!LooksResolvableOnThisPc(ExpandWindowsPath(normPath))) missing++;
                }

                exceptOut.Add(new JsonObject
                {
                    ["appName"] = appName,
                    ["appPath"] = normPath,
                    ["packageName"] = packageName
                });
            }

            template["Conf/ExceptApps"] = exceptOut;

            // Keep the nested Conf object used by existing version 1 AUH templates.
            var confOut = new JsonObject();
            CopySettings(backup, confOut, AppSettings, destinationPrefix: "");
            CopySettings(backup, confOut, AdvancedSettings, destinationPrefix: "");
            CopySettings(backup, confOut, OtherTemplateSettings, destinationPrefix: "");
            template["Conf"] = confOut;

            // Mark as template
            template["AUH/Meta"] = new JsonObject
            {
                ["type"] = "template",
                ["version"] = 1,
                ["created_utc"] = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss'Z'"),
                ["note"] = "No VPN keys / servers included."
            };

            var json = template.ToJsonString(JsonOpts);
            return new TemplateResult(json, totalPaths, missing);
        }

        public BuildResult BuildWorkingBackup(
            string templatePath,
            string myBackupPath,
            string savePath,
            bool expandPathsOnThisPc,
            bool overrideAdvancedSettings)
        {
            var template = LoadJsonObject(templatePath);
            var my = LoadJsonObject(myBackupPath);
            RequireWindowsBackup(template);
            RequireWindowsBackup(my);

            if (template["Conf/ExceptApps"] is not JsonArray tplExcept)
                throw new InvalidDataException(Loc.T("L_ErrTemplateAppsMissing"));

            var newExcept = new JsonArray();

            int totalPaths = 0;
            int missing = 0;
            int omittedProtectedPaths = 0;
            bool hasUsableExclusion = false;

            foreach (var n in tplExcept)
            {
                if (n is not JsonObject o) continue;

                var appName = o["appName"]?.GetValue<string>() ?? "";
                var appPath = o["appPath"]?.GetValue<string>() ?? "";
                var packageName = o["packageName"]?.GetValue<string>() ?? "";

                var p = expandPathsOnThisPc ? ExpandWindowsPath(appPath) : appPath;
                // Omit protected paths even when placeholders are kept in the output.
                if (GenerationProtection.IsProtectedPath(appPath) ||
                    (p != appPath && GenerationProtection.IsProtectedPath(p)))
                {
                    omittedProtectedPaths++;
                    continue;
                }

                if (!string.IsNullOrWhiteSpace(p))
                {
                    totalPaths++;
                    if (!LooksResolvableOnThisPc(p)) missing++;
                }

                if (!string.IsNullOrWhiteSpace(p) || !string.IsNullOrWhiteSpace(packageName))
                    hasUsableExclusion = true;

                newExcept.Add(new JsonObject
                {
                    ["appName"] = appName,
                    ["appPath"] = p,
                    ["packageName"] = packageName
                });
            }

            if (omittedProtectedPaths > 0 && !hasUsableExclusion)
                throw new InvalidDataException(Loc.T("L_ProtectionWouldEmptyList"));

            my["Conf/ExceptApps"] = newExcept;

            // Amnezia restores settings from flattened keys in the backup.
            CopySettings(template, my, AppSettings, destinationPrefix: "Conf/");
            if (overrideAdvancedSettings)
                CopySettings(template, my, AdvancedSettings, destinationPrefix: "Conf/");

            // 3) Mark as built backup (not original)
            my["AUH/Meta"] = new JsonObject
            {
                ["type"] = "built-backup",
                ["version"] = 1,
                ["created_utc"] = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss'Z'"),
                ["source_template"] = Path.GetFileName(templatePath)
            };

            SaveText(savePath, my.ToJsonString(JsonOpts));
            return new BuildResult(totalPaths, missing, omittedProtectedPaths);
        }

        public void SaveText(string path, string text) => File.WriteAllText(path, text);

        private static void RequireWindowsBackup(JsonObject backup)
        {
            if (!BackupCompatibility.IsWindowsOrLegacyBackup(backup))
                throw new InvalidDataException(Loc.T("L_ErrBackupPlatform"));
        }

        private static JsonObject LoadJsonObject(string path)
        {
            var text = File.ReadAllText(path);

            JsonNode? node;
            try { node = JsonNode.Parse(text); }
            catch (Exception ex) { throw new Exception($"Invalid JSON: {ex.Message}"); }

            if (node is not JsonObject obj)
                throw new Exception("Root JSON is not an object.");

            return obj;
        }

        // Deep copy via JSON roundtrip (works everywhere, no Clone dependency)
        private static JsonNode DeepCopy(JsonNode node)
        {
            var s = node.ToJsonString();
            return JsonNode.Parse(s)!;
        }

        private static void CopySettings(JsonObject source, JsonObject destination, string[] keys, string destinationPrefix)
        {
            var legacyConf = source["Conf"] as JsonObject;

            foreach (var key in keys)
            {
                if (!source.TryGetPropertyValue("Conf/" + key, out var value))
                    value = legacyConf?[key];

                if (value is not null)
                    destination[destinationPrefix + key] = DeepCopy(value);
            }
        }

        // -------- Path normalization --------

        private static string NormalizeWindowsPath(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return path;

            var p = path.Replace("\\", "/");

            var windir = (Environment.GetEnvironmentVariable("WINDIR") ?? "C:/Windows").Replace("\\", "/");
            var pf = (Environment.GetEnvironmentVariable("ProgramFiles") ?? "C:/Program Files").Replace("\\", "/");
            var pfx86 = (Environment.GetEnvironmentVariable("ProgramFiles(x86)") ?? "C:/Program Files (x86)").Replace("\\", "/");

            if (p.StartsWith(pfx86 + "/", StringComparison.OrdinalIgnoreCase))
                return "%ProgramFiles(x86)%" + p[pfx86.Length..];
            if (p.StartsWith(pf + "/", StringComparison.OrdinalIgnoreCase))
                return "%ProgramFiles%" + p[pf.Length..];
            if (p.StartsWith(windir + "/", StringComparison.OrdinalIgnoreCase))
                return "%WINDIR%" + p[windir.Length..];

            return p;
        }

        private static string ExpandWindowsPath(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return path;

            var p = path.Replace("\\", "/");

            p = p.Replace("%WINDIR%", (Environment.GetEnvironmentVariable("WINDIR") ?? "C:/Windows").Replace("\\", "/"), StringComparison.OrdinalIgnoreCase);
            p = p.Replace("%ProgramFiles%", (Environment.GetEnvironmentVariable("ProgramFiles") ?? "C:/Program Files").Replace("\\", "/"), StringComparison.OrdinalIgnoreCase);
            p = p.Replace("%ProgramFiles(x86)%", (Environment.GetEnvironmentVariable("ProgramFiles(x86)") ?? "C:/Program Files (x86)").Replace("\\", "/"), StringComparison.OrdinalIgnoreCase);

            return p;
        }

        private static bool LooksResolvableOnThisPc(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return true;
            var p = path.Replace("/", "\\");

            try
            {
                return File.Exists(p);
            }
            catch { return false; }
        }
    }
}
