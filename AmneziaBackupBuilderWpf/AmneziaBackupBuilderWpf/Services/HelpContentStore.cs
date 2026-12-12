using System;
using System.IO;
using System.Text;
using AmneziaBackupBuilderWpf.Localization;
using AmneziaBackupBuilderWpf.Models;

namespace AmneziaBackupBuilderWpf.Services
{
    public sealed class HelpContentStore
    {
        public static HelpContentStore Instance { get; } = new();

        private HelpContentStore() { }

        // Compatibility: HelpVm expects Load(...)
        public string Load(string sectionKey) => Get(sectionKey);

        public string Load(string lang, string sectionKey) => Get(sectionKey, lang);

        public string Load(HelpSection section) => Get(Map(section));

        // Uses current UI language
        public string Get(string sectionKey)
        {
            var lang = (Loc.Instance.Lang == "en") ? "en" : "ru";
            return Get(sectionKey, lang);
        }

        public string Get(string sectionKey, string lang)
        {
            sectionKey = (sectionKey ?? "").Trim().ToLowerInvariant();
            if (string.IsNullOrWhiteSpace(sectionKey))
                sectionKey = "about";

            lang = (lang == "en") ? "en" : "ru";

            // Try requested language, then fallback to en
            var txt = TryLoad(lang, sectionKey)
                   ?? TryLoad("en", sectionKey);

            if (txt != null)
                return txt;

            return Loc.TF("L_HelpMissingText", sectionKey);
        }

        private static string? TryLoad(string lang, string sectionKey)
        {
            try
            {
                // Help files are copied to output: /Help/{lang}/{section}.md
                var baseDir = AppDomain.CurrentDomain.BaseDirectory;
                var path = Path.Combine(baseDir, "Help", lang, $"{sectionKey}.md");
                if (!File.Exists(path))
                    return null;

                return File.ReadAllText(path, Encoding.UTF8);
            }
            catch
            {
                return null;
            }
        }

        private static string Map(HelpSection section) => section switch
        {
            HelpSection.About => "about",
            HelpSection.QuickStart => "quickstart",
            HelpSection.Solutions => "solutions",
            HelpSection.Faq => "faq",
            _ => "about"
        };
    }
}
