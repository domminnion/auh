using System;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Windows;

namespace AmneziaBackupBuilderWpf.Localization
{
    public sealed class Loc : INotifyPropertyChanged
    {
        public static Loc Instance { get; } = new Loc();

        public event PropertyChangedEventHandler? PropertyChanged;

        private string _lang = "ru";
        public string Lang
        {
            get => _lang;
            private set
            {
                if (_lang == value) return;
                _lang = value;
                OnChanged(nameof(Lang));
            }
        }

        private Loc() { }

        public string this[string key]
        {
            get
            {
                try
                {
                    if (Application.Current?.Resources[key] is string s)
                        return s;
                }
                catch { }
                return key;
            }
        }

        public static string T(string key) => Instance[key];

        public static string TF(string formatKey, params object?[] args)
        {
            var fmt = Instance[formatKey];
            try
            {
                var culture = Instance.Lang == "en"
                    ? CultureInfo.GetCultureInfo("en-US")
                    : CultureInfo.GetCultureInfo("ru-RU");
                return string.Format(culture, fmt, args);
            }
            catch
            {
                return fmt;
            }
        }

        public void SetLang(string lang)
        {
            lang = (lang ?? "").Trim().ToLowerInvariant();
            if (lang != "ru" && lang != "en")
                lang = "ru";

            // ВАЖНО: сначала попробуем подменить словарь, но не падаем, если путь не найден
            ApplyLanguageDictionarySafe(lang);

            Lang = lang;

            // обновляет биндинги вида {Binding [KEY]} и Loc.T(...)
            OnChanged("Item[]");
        }

        private static void ApplyLanguageDictionarySafe(string lang)
        {
            var app = Application.Current;
            if (app == null) return;

            // кандидаты: проект у тебя уже мигрировал между папками ("Resources", "Localization", корень)
            string[] candidates = lang == "en"
                ? new[]
                {
                    "Strings.en.xaml",
                    "Resources/Strings.en.xaml",
                    "Localization/Strings.en.xaml",
                    "Localisation/Strings.en.xaml"
                }
                : new[]
                {
                    "Strings.ru.xaml",
                    "Resources/Strings.ru.xaml",
                    "Localization/Strings.ru.xaml",
                    "Localisation/Strings.ru.xaml"
                };

            // удаляем старый словарь (любой ru/en, где бы он ни лежал)
            var old = app.Resources.MergedDictionaries.FirstOrDefault(d =>
                d.Source != null &&
                (d.Source.OriginalString.EndsWith("Strings.ru.xaml", StringComparison.OrdinalIgnoreCase) ||
                 d.Source.OriginalString.EndsWith("Strings.en.xaml", StringComparison.OrdinalIgnoreCase)));

            if (old != null)
                app.Resources.MergedDictionaries.Remove(old);

            // пробуем подключить новый — по очереди, без краша
            foreach (var rel in candidates)
            {
                try
                {
                    var dict = new ResourceDictionary
                    {
                        Source = new Uri(rel, UriKind.Relative)
                    };
                    app.Resources.MergedDictionaries.Add(dict);
                    return; // успех
                }
                catch
                {
                    // пробуем следующий путь
                }
            }

            // если все пути мимо — просто ничего не делаем (останется старый/пустой словарь),
            // главное: НЕ падать при старте приложения.
        }

        private void OnChanged(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
