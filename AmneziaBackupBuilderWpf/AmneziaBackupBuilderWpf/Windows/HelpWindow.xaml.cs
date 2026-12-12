using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Navigation;
using AmneziaBackupBuilderWpf.Localization;

namespace AmneziaBackupBuilderWpf.Windows
{
    public partial class HelpWindow : Window
    {
        private readonly Dictionary<string, HelpDef> _map =
            new(StringComparer.OrdinalIgnoreCase)
            {
                ["about"] = new HelpDef(
                    ruTitle: "О программе",
                    enTitle: "About",
                    keys: new[] { "about" },
                    aliases: new[]
                    {
                        "О программе", "О_программе", "О-программе",
                        "about_ru", "about-en"
                    }
                ),

                ["quick"] = new HelpDef(
                    ruTitle: "Быстрый старт",
                    enTitle: "Quick start",
                    keys: new[] { "quick", "quickstart" },
                    aliases: new[]
                    {
                        "quick_start",
                        "Быстрый старт", "Быстрый_старт", "Быстрый-старт",
                        "quick start", "quick-start", "quickstart", "QuickStart"
                    }
                ),

                ["modes"] = new HelpDef(
                    ruTitle: "Режимы работы",
                    enTitle: "Modes",
                    keys: new[] { "modes" },
                    aliases: new[]
                    {
                        "Режимы работы", "Режимы_работы", "Режимы-работы",
                        "modes_ru", "work_modes", "work-modes", "modes-en"
                    }
                ),

                ["exchange"] = new HelpDef(
                    ruTitle: "Обмен конфигурациями",
                    enTitle: "Configuration exchange",
                    keys: new[] { "exchange" },
                    aliases: new[]
                    {
                        "Обмен конфигурациями", "Обмен_конфигурациями", "Обмен-конфигурациями",
                        "config_exchange", "configuration_exchange", "config-exchange"
                    }
                ),

                ["solutions"] = new HelpDef(
                    ruTitle: "Рекомендуемые решения",
                    enTitle: "Recommended solutions",
                    keys: new[] { "solutions" },
                    aliases: new[]
                    {
                        "Рекомендуемые решения", "Рекомендуемые_решения", "Рекомендуемые-решения",
                        "Готовые решения", "Готовые_решения", "Готовые-решения"
                    }
                ),

                ["faq"] = new HelpDef(
                    ruTitle: "FAQ",
                    enTitle: "FAQ",
                    keys: new[] { "faq" },
                    aliases: new[] { "FAQ", "ЧаВо", "Вопросы", "Часто задаваемые вопросы" }
                ),
            };

        private readonly List<HelpNavState> _history = new();
        private int _historyIndex = -1;
        private bool _suppressHistory;
        private string _currentTag = "";
        private string _pendingAnchor = "";

        public HelpWindow()
        {
            InitializeComponent();

            Title = Loc.T("L_HelpTitle");

            Loaded += (_, __) =>
            {
                if (SectionsList.Items.Count > 0 && SectionsList.SelectedIndex < 0)
                    SectionsList.SelectedIndex = 0;

                UpdateNavButtons();
            };
        }

        private void SectionsList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (SectionsList.SelectedItem is not ListBoxItem item)
                return;

            var tag = (item.Tag?.ToString() ?? "").Trim();
            if (tag.Length == 0)
                return;

            NavigateToSection(tag, anchor: "", addToHistory: !_suppressHistory);
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            if (_historyIndex <= 0)
                return;

            _historyIndex--;
            var state = _history[_historyIndex];

            _suppressHistory = true;
            try
            {
                SelectListItemByTag(state.Tag);
                NavigateToSection(state.Tag, state.Anchor, addToHistory: false);
            }
            finally
            {
                _suppressHistory = false;
                UpdateNavButtons();
            }
        }

        private void ForwardButton_Click(object sender, RoutedEventArgs e)
        {
            if (_historyIndex < 0 || _historyIndex >= _history.Count - 1)
                return;

            _historyIndex++;
            var state = _history[_historyIndex];

            _suppressHistory = true;
            try
            {
                SelectListItemByTag(state.Tag);
                NavigateToSection(state.Tag, state.Anchor, addToHistory: false);
            }
            finally
            {
                _suppressHistory = false;
                UpdateNavButtons();
            }
        }

        private void NavigateToSection(string tag, string? anchor, bool addToHistory)
        {
            if (!_map.TryGetValue(tag, out var def))
                return;

            Title = Loc.T("L_HelpTitle");

            var isEn = string.Equals(Loc.Instance.Lang, "en", StringComparison.OrdinalIgnoreCase);
            SectionTitle.Text = isEn ? def.EnTitle : def.RuTitle;

            var text = LoadHelpTextSmart(def, wantEn: isEn);

            _currentTag = tag;
            _pendingAnchor = anchor ?? "";

            HelpRichText.Document = BuildDocument(text ?? "", isEn);
            HelpRichText.CaretPosition = HelpRichText.Document.ContentStart;

            if (addToHistory)
                PushHistory(tag, anchor);

            UpdateNavButtons();
        }

        private void PushHistory(string tag, string? anchor)
        {
            var state = new HelpNavState(tag ?? "", anchor ?? "");

            if (_historyIndex >= 0 && _historyIndex < _history.Count)
            {
                var current = _history[_historyIndex];
                if (string.Equals(current.Tag, state.Tag, StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(current.Anchor, state.Anchor, StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }
            }

            if (_historyIndex < _history.Count - 1)
                _history.RemoveRange(_historyIndex + 1, _history.Count - _historyIndex - 1);

            _history.Add(state);
            _historyIndex = _history.Count - 1;
            UpdateNavButtons();
        }

        private void UpdateNavButtons()
        {
            if (BackButton != null)
                BackButton.IsEnabled = _historyIndex > 0;

            if (ForwardButton != null)
                ForwardButton.IsEnabled = _historyIndex >= 0 && _historyIndex < _history.Count - 1;
        }

        private void SelectListItemByTag(string tag)
        {
            foreach (var obj in SectionsList.Items)
            {
                if (obj is ListBoxItem lbi &&
                    string.Equals(lbi.Tag?.ToString(), tag, StringComparison.OrdinalIgnoreCase))
                {
                    SectionsList.SelectedItem = lbi;
                    break;
                }
            }
        }

        // ===== Load text from embedded resources (smart search + fallback) =====

        private static string LoadHelpTextSmart(HelpDef def, bool wantEn)
        {
            var lang1 = wantEn ? "en" : "ru";
            var lang2 = wantEn ? "ru" : "en";

            string[] exts = { ".txt", ".md" };

            foreach (var candidateSuffix in EnumerateCandidateResourceSuffixes(lang1, def.Keys, def.Aliases, exts))
            {
                var resourceName = FindResourceBySuffix(candidateSuffix);
                if (resourceName != null)
                {
                    var text = SafeReadAllTextResource(resourceName);
                    if (!string.IsNullOrWhiteSpace(text))
                        return text;
                }
            }

            foreach (var candidateSuffix in EnumerateCandidateResourceSuffixes(lang2, def.Keys, def.Aliases, exts))
            {
                var resourceName = FindResourceBySuffix(candidateSuffix);
                if (resourceName != null)
                {
                    var text = SafeReadAllTextResource(resourceName);
                    if (!string.IsNullOrWhiteSpace(text))
                        return text;
                }
            }

            var fuzzy = FuzzyFindResource(lang1, def, exts);
            if (fuzzy != null)
            {
                var text = SafeReadAllTextResource(fuzzy);
                if (!string.IsNullOrWhiteSpace(text))
                    return text;
            }

            fuzzy = FuzzyFindResource(lang2, def, exts);
            if (fuzzy != null)
            {
                var text = SafeReadAllTextResource(fuzzy);
                if (!string.IsNullOrWhiteSpace(text))
                    return text;
            }

            if (wantEn)
            {
                return "English help is not available yet.\n" +
                       "To add it, create this file in project:\n" +
                       $"  Help\\en\\{def.Keys.First()}.md (or .txt)\n\n" +
                       "Showing Russian text below:\n\n" +
                       "(No Russian embedded help found either)";
            }

            return "Файл встроенной справки не найден.\n" +
                   "Создай файл в проекте:\n" +
                   $"  Help\\ru\\{def.Keys.First()}.md (или .txt)";
        }

        private static IEnumerable<string> EnumerateCandidateResourceSuffixes(
            string lang,
            IEnumerable<string> keys,
            IEnumerable<string> aliases,
            IEnumerable<string> exts)
        {
            var names = keys.Concat(aliases)
                            .Where(x => !string.IsNullOrWhiteSpace(x))
                            .Select(x => x.Trim())
                            .Distinct(StringComparer.OrdinalIgnoreCase)
                            .ToList();

            foreach (var name in names)
            {
                foreach (var ext in exts)
                {
                    yield return $".Help.{lang}.{name}{ext}";
                }
            }
        }

        private static string? FindResourceBySuffix(string suffix)
        {
            return GetHelpResourceNames()
                .FirstOrDefault(x => x.EndsWith(suffix, StringComparison.OrdinalIgnoreCase));
        }

        private static string? FuzzyFindResource(string lang, HelpDef def, string[] exts)
        {
            var prefix = $".Help.{lang}.";

            var resources = GetHelpResourceNames()
                .Where(x => x.IndexOf(prefix, StringComparison.OrdinalIgnoreCase) >= 0)
                .Where(x => exts.Any(ext => x.EndsWith(ext, StringComparison.OrdinalIgnoreCase)))
                .ToList();

            var expected = def.Keys.Concat(def.Aliases)
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Select(NormalizeToken)
                .Where(x => x.Length > 0)
                .Distinct()
                .ToList();

            if (expected.Count == 0)
                return null;

            foreach (var resource in resources)
            {
                var stem = ExtractResourceStem(resource, lang, exts);
                if (stem == null)
                    continue;

                var norm = NormalizeToken(stem);
                if (expected.Contains(norm))
                    return resource;
            }

            foreach (var resource in resources)
            {
                var stem = ExtractResourceStem(resource, lang, exts);
                if (stem == null)
                    continue;

                var norm = NormalizeToken(stem);
                if (expected.Any(x => norm.Contains(x) || x.Contains(norm)))
                    return resource;
            }

            return null;
        }

        private static List<string> GetHelpResourceNames()
        {
            return Assembly.GetExecutingAssembly()
                .GetManifestResourceNames()
                .Where(x => x.IndexOf(".Help.", StringComparison.OrdinalIgnoreCase) >= 0)
                .ToList();
        }

        private static string? ExtractResourceStem(string resourceName, string lang, IEnumerable<string> exts)
        {
            var marker = $".Help.{lang}.";
            var idx = resourceName.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
            if (idx < 0)
                return null;

            var relative = resourceName[(idx + marker.Length)..];

            foreach (var ext in exts.OrderByDescending(x => x.Length))
            {
                if (relative.EndsWith(ext, StringComparison.OrdinalIgnoreCase))
                    return relative[..^ext.Length];
            }

            return null;
        }

        private static string NormalizeToken(string s)
        {
            s = (s ?? "").Trim().ToLowerInvariant();
            s = s.Replace('-', '_')
                 .Replace(' ', '_')
                 .Replace('.', '_');

            while (s.Contains("__"))
                s = s.Replace("__", "_");

            return s.Trim('_');
        }

        private static string SafeReadAllTextResource(string resourceName)
        {
            try
            {
                var asm = Assembly.GetExecutingAssembly();
                using var stream = asm.GetManifestResourceStream(resourceName);

                if (stream == null)
                    return $"Не удалось открыть встроенный ресурс справки:\n{resourceName}";

                using var reader = new StreamReader(stream);
                return WebUtility.HtmlDecode(reader.ReadToEnd());
            }
            catch (Exception ex)
            {
                return $"Не удалось прочитать встроенный ресурс справки:\n{resourceName}\n\n{ex.Message}";
            }
        }

        // ===== Markdown normalization =====

        private static string NormalizeInlineMarkdown(string text)
        {
            if (string.IsNullOrEmpty(text))
                return "";

            text = text.Replace(@"\*\*", "**")
                       .Replace(@"\*", "*")
                       .Replace(@"\`", "`")
                       .Replace(@"\_", "_");

            text = text.Replace("**", "")
                       .Replace("__", "")
                       .Replace("`", "");

            text = Regex.Replace(text, @"\\([*_`])", "$1");

            return text;
        }

        // ===== Rendering =====

        private FlowDocument BuildDocument(string text, bool isEn)
        {
            Brush accent = TryBrush("AccentBrush", Brushes.SeaGreen);
            Brush subtle = Brushes.DimGray;

            Brush warn = TryBrush("HelpOrangeBrush", Brushes.DarkOrange);
            Brush ok = TryBrush("HelpGreenBrush", Brushes.SeaGreen);
            Brush info = TryBrush("HelpBlueBrush", Brushes.SteelBlue);
            Brush neutral = TryBrush("BorderBrushBase", Brushes.Gray);

            var rules = BuildHighlightRules(accent, warn, info);

            var doc = new FlowDocument
            {
                PagePadding = new Thickness(4),
                TextAlignment = TextAlignment.Left,
                FontFamily = new FontFamily("Segoe UI"),
                FontSize = 15.4,
                LineHeight = 23
            };

            text = NormalizeInlineMarkdown(text ?? "");
            var lines = text.Replace("\r\n", "\n").Split('\n');

            var headerOrder = ExtractTocHeaders(lines);

            bool firstMeaningfulLineHandled = false;
            int blankStreak = 0;

            var bulletBuffer = new List<string>();
            var stepBuffer = new List<(string num, string text)>();

            Paragraph? titleParagraph = null;
            var anchors = new Dictionary<string, TextPointer>(StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < lines.Length; i++)
            {
                var line = (lines[i] ?? "").TrimEnd();
                var t = line.Trim();

                if (t.Length == 0)
                {
                    blankStreak++;
                    if (blankStreak >= 2)
                        continue;

                    FlushBuffers();
                    doc.Blocks.Add(new Paragraph(new Run("")) { Margin = new Thickness(0, 4, 0, 4) });
                    continue;
                }

                blankStreak = 0;

                if (IsRuler(t))
                {
                    FlushBuffers();
                    doc.Blocks.Add(BuildDivider(neutral));
                    continue;
                }

                if (!firstMeaningfulLineHandled && LooksLikeTopTitle(t))
                {
                    firstMeaningfulLineHandled = true;
                    FlushBuffers();
                    titleParagraph = BuildTitleLine(t, rules);
                    doc.Blocks.Add(titleParagraph);
                    continue;
                }

                firstMeaningfulLineHandled = true;

                if (TryParseMarkdownHeader(t, out var mdHeader))
                {
                    FlushBuffers();
                    var headerBlock = BuildSectionHeader(mdHeader, accent);
                    doc.Blocks.Add(headerBlock);
                    if (!anchors.ContainsKey(mdHeader))
                        anchors[mdHeader] = headerBlock.ContentStart;
                    continue;
                }

                if (TryParseEmojiCallout(t, out var calloutKind, out var calloutTitle))
                {
                    FlushBuffers();

                    var bodyLines = new List<string>();
                    int j = i + 1;
                    for (; j < lines.Length; j++)
                    {
                        var nextRaw = lines[j] ?? "";
                        var next = nextRaw.Trim();

                        if (next.Length == 0)
                        {
                            if (bodyLines.Count == 0)
                                continue;
                            break;
                        }

                        if (IsRuler(next) ||
                            TryParseMarkdownHeader(next, out _) ||
                            TryParseStepHeader(next, out _) ||
                            StartsWithImportant(next, isEn) ||
                            TryParseEmojiCallout(next, out _, out _))
                        {
                            break;
                        }

                        bodyLines.Add(nextRaw.TrimEnd());
                    }

                    var bodyText = string.Join("\n", bodyLines).Trim();

                    var (brush, bgAlpha) = calloutKind switch
                    {
                        CalloutKind.Warning => (warn, (byte)26),
                        CalloutKind.Note => (info, (byte)22),
                        _ => (ok, (byte)20)
                    };

                    doc.Blocks.Add(BuildCallout(calloutTitle, bodyText, brush, bgAlpha, rules));
                    i = j - 1;
                    continue;
                }

                if (StartsWithImportant(t, isEn))
                {
                    FlushBuffers();

                    var prefix = GetImportantPrefix(t, isEn);
                    var rest = RemoveImportantPrefix(t, isEn).Trim();

                    var kind = ClassifyImportant(prefix, isEn);
                    var (title, brush, bgAlpha) = kind switch
                    {
                        CalloutKind.Warning => (isEn ? "⚠ IMPORTANT" : "⚠ ВАЖНО", warn, (byte)26),
                        CalloutKind.Note => (isEn ? "ℹ NOTE" : "ℹ ПРИМЕЧАНИЕ", info, (byte)22),
                        _ => (isEn ? "✅ TIP" : "✅ СОВЕТ", ok, (byte)20)
                    };

                    doc.Blocks.Add(BuildCallout(title, rest, brush, bgAlpha, rules));
                    continue;
                }

                if (TryParseStepHeader(t, out var stepHeader))
                {
                    FlushBuffers();
                    var headerBlock = BuildSectionHeader(stepHeader, accent);
                    doc.Blocks.Add(headerBlock);
                    if (!anchors.ContainsKey(stepHeader))
                        anchors[stepHeader] = headerBlock.ContentStart;
                    continue;
                }

                if (t.EndsWith(":") && t.Length <= 36)
                {
                    FlushBuffers();
                    doc.Blocks.Add(BuildLabelLine(t, subtle));
                    continue;
                }

                if (IsBullet(t, out var bulletText))
                {
                    FlushBuffersStepsOnly();
                    bulletBuffer.Add(bulletText);
                    continue;
                }

                if (IsNumbered(t, out var num, out var stepText))
                {
                    FlushBuffersBulletsOnly();
                    stepBuffer.Add((num, stepText));
                    continue;
                }

                FlushBuffers();
                doc.Blocks.Add(BuildParagraph(t, rules));
            }

            FlushBuffers();

            var tocItems = headerOrder
                .Where(h => anchors.ContainsKey(h))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Select(h => (Header: h, Target: anchors[h]))
                .ToList();

            if (tocItems.Count >= 2)
            {
                var toc = BuildTocSection(tocItems, accent, info, isEn);
                if (titleParagraph != null)
                    doc.Blocks.InsertAfter(titleParagraph, toc);
                else if (doc.Blocks.FirstBlock != null)
                    doc.Blocks.InsertBefore(doc.Blocks.FirstBlock, toc);
                else
                    doc.Blocks.Add(toc);
            }

            if (!string.IsNullOrWhiteSpace(_pendingAnchor) &&
                anchors.TryGetValue(_pendingAnchor, out var target))
            {
                _pendingAnchor = "";
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    ScrollAnchorToTop(target);
                }), System.Windows.Threading.DispatcherPriority.Background);
            }

            return doc;

            void FlushBuffers()
            {
                if (bulletBuffer.Count > 0)
                {
                    doc.Blocks.Add(BuildBullets(bulletBuffer, accent, rules));
                    bulletBuffer.Clear();
                }

                if (stepBuffer.Count > 0)
                {
                    doc.Blocks.Add(BuildSteps(stepBuffer, accent, rules));
                    stepBuffer.Clear();
                }
            }

            void FlushBuffersBulletsOnly()
            {
                if (bulletBuffer.Count > 0)
                {
                    doc.Blocks.Add(BuildBullets(bulletBuffer, accent, rules));
                    bulletBuffer.Clear();
                }
            }

            void FlushBuffersStepsOnly()
            {
                if (stepBuffer.Count > 0)
                {
                    doc.Blocks.Add(BuildSteps(stepBuffer, accent, rules));
                    stepBuffer.Clear();
                }
            }
        }

        private void ScrollAnchorToTop(TextPointer target)
        {
            if (target == null || HelpRichText == null)
                return;

            HelpRichText.Focus();
            HelpRichText.CaretPosition = target;

            target.Paragraph?.BringIntoView();

            Dispatcher.BeginInvoke(new Action(() =>
            {
                try
                {
                    var sv = FindDescendant<ScrollViewer>(HelpRichText);
                    if (sv == null)
                    {
                        target.Paragraph?.BringIntoView();
                        return;
                    }

                    Rect rect = target.GetCharacterRect(LogicalDirection.Forward);

                    if (!double.IsNaN(rect.Top) && !double.IsInfinity(rect.Top))
                    {
                        const double topPadding = 10.0;
                        double newOffset = sv.VerticalOffset + rect.Top - topPadding;
                        if (newOffset < 0) newOffset = 0;
                        sv.ScrollToVerticalOffset(newOffset);
                    }
                    else
                    {
                        target.Paragraph?.BringIntoView();
                    }
                }
                catch
                {
                    target.Paragraph?.BringIntoView();
                }
            }), System.Windows.Threading.DispatcherPriority.Background);
        }

        private static T? FindDescendant<T>(DependencyObject root) where T : DependencyObject
        {
            if (root == null)
                return null;

            int count = VisualTreeHelper.GetChildrenCount(root);
            for (int i = 0; i < count; i++)
            {
                var child = VisualTreeHelper.GetChild(root, i);

                if (child is T found)
                    return found;

                var nested = FindDescendant<T>(child);
                if (nested != null)
                    return nested;
            }

            return null;
        }

        private List<string> ExtractTocHeaders(string[] lines)
        {
            var result = new List<string>();
            bool firstMeaningfulLineHandled = false;

            foreach (var raw in lines)
            {
                var t = (raw ?? "").Trim();
                if (string.IsNullOrWhiteSpace(t))
                    continue;

                if (IsRuler(t))
                    continue;

                if (!firstMeaningfulLineHandled && LooksLikeTopTitle(t))
                {
                    firstMeaningfulLineHandled = true;
                    continue;
                }

                firstMeaningfulLineHandled = true;

                if (TryParseMarkdownHeader(t, out var mdHeader))
                {
                    result.Add(mdHeader);
                    continue;
                }

                if (TryParseStepHeader(t, out var stepHeader))
                    result.Add(stepHeader);
            }

            return result;
        }

        private static bool TryParseMarkdownHeader(string t, out string header)
        {
            header = "";
            if (!t.StartsWith("## "))
                return false;

            header = t.Substring(3).Trim();
            return header.Length > 0;
        }

        private static bool TryParseStepHeader(string t, out string header)
        {
            header = "";
            if (!t.StartsWith("Шаг ", StringComparison.OrdinalIgnoreCase))
                return false;

            if (!t.Contains('.'))
                return false;

            header = t.Trim();
            return header.Length > 0;
        }

        private static bool TryParseEmojiCallout(string t, out CalloutKind kind, out string title)
        {
            kind = CalloutKind.Note;
            title = "";

            if (t.StartsWith("⚠️ "))
            {
                kind = CalloutKind.Warning;
                title = t;
                return true;
            }

            if (t.StartsWith("⚠ "))
            {
                kind = CalloutKind.Warning;
                title = t;
                return true;
            }

            if (t.StartsWith("💡 "))
            {
                kind = CalloutKind.Tip;
                title = t;
                return true;
            }

            if (t.StartsWith("🔧 "))
            {
                kind = CalloutKind.Note;
                title = t;
                return true;
            }

            return false;
        }

        // ===== Blocks =====

        private Paragraph BuildTitleLine(string line, List<HighlightRule> rules)
        {
            var p = new Paragraph
            {
                FontSize = 24,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 0, 0, 12)
            };

            AddEmojiLeadAndHighlights(p.Inlines, line, rules, isTitle: true);
            return p;
        }

        private Paragraph BuildSectionHeader(string header, Brush accentBrush)
        {
            var p = new Paragraph
            {
                Margin = new Thickness(0, 18, 0, 10),
                FontSize = 18,
                FontWeight = FontWeights.SemiBold,
                Background = new SolidColorBrush(Color.FromArgb(18, 0, 0, 0))
            };

            p.Inlines.Add(new Run("▌ ")
            {
                Foreground = accentBrush,
                FontWeight = FontWeights.Bold
            });

            p.Inlines.Add(new Run(header)
            {
                Foreground = Brushes.Black
            });

            return p;
        }

        private Paragraph BuildDivider(Brush neutral)
        {
            var p = new Paragraph
            {
                Margin = new Thickness(0, 10, 0, 10)
            };

            p.Inlines.Add(new Run("────────────────────────")
            {
                Foreground = neutral,
                FontSize = 13.5
            });

            return p;
        }

        private Section BuildTocSection(
            List<(string Header, TextPointer Target)> items,
            Brush accent,
            Brush info,
            bool isEn)
        {
            var section = new Section
            {
                Margin = new Thickness(0, 0, 0, 16)
            };

            var title = new Paragraph
            {
                Margin = new Thickness(0, 0, 0, 6),
                FontWeight = FontWeights.SemiBold
            };
            title.Inlines.Add(new Run(isEn ? "Contents" : "Содержание")
            {
                Foreground = accent
            });
            section.Blocks.Add(title);

            foreach (var item in items)
            {
                var p = new Paragraph
                {
                    Margin = new Thickness(0, 0, 0, 2)
                };

                p.Inlines.Add(new Run("• ")
                {
                    Foreground = accent,
                    FontWeight = FontWeights.SemiBold
                });

                var link = new Hyperlink(new Run(item.Header))
                {
                    Foreground = info,
                    TextDecorations = TextDecorations.Underline
                };

                link.Click += (_, __) =>
                {
                    if (!string.IsNullOrWhiteSpace(_currentTag))
                        PushHistory(_currentTag, item.Header);

                    ScrollAnchorToTop(item.Target);
                    UpdateNavButtons();
                };

                p.Inlines.Add(link);
                section.Blocks.Add(p);
            }

            section.Blocks.Add(new Paragraph(new Run("")) { Margin = new Thickness(0, 4, 0, 8) });
            return section;
        }

        private Paragraph BuildLabelLine(string label, Brush color)
        {
            var p = new Paragraph { Margin = new Thickness(0, 10, 0, 4) };
            p.Inlines.Add(new Run(label)
            {
                FontWeight = FontWeights.SemiBold,
                Foreground = color
            });
            return p;
        }

        private Paragraph BuildParagraph(string line, List<HighlightRule> rules)
        {
            var p = new Paragraph
            {
                Margin = new Thickness(0, 0, 0, 10),
                TextAlignment = TextAlignment.Left
            };

            AddEmojiLeadAndHighlights(p.Inlines, line, rules, isTitle: false);
            return p;
        }

        private Block BuildCallout(string title, string body, Brush brush, byte bgAlpha, List<HighlightRule> rules)
        {
            var baseColor = brush is SolidColorBrush sb ? sb.Color : Colors.DarkGray;

            var section = new Section
            {
                Margin = new Thickness(0, 12, 0, 14)
            };

            var titleP = new Paragraph
            {
                Margin = new Thickness(0, 0, 0, 2),
                Background = new SolidColorBrush(Color.FromArgb(bgAlpha, baseColor.R, baseColor.G, baseColor.B))
            };
            titleP.Inlines.Add(new Run("▌ ")
            {
                Foreground = brush,
                FontWeight = FontWeights.Bold
            });
            titleP.Inlines.Add(new Run(title)
            {
                FontWeight = FontWeights.SemiBold,
                Foreground = brush
            });
            section.Blocks.Add(titleP);

            if (!string.IsNullOrWhiteSpace(body))
            {
                var bodyP = new Paragraph
                {
                    Margin = new Thickness(0, 0, 0, 0),
                    Background = new SolidColorBrush(Color.FromArgb((byte)(bgAlpha / 2), baseColor.R, baseColor.G, baseColor.B))
                };
                bodyP.Inlines.Add(new Run("  "));
                AddTextWithHighlights(bodyP.Inlines, body, rules);
                section.Blocks.Add(bodyP);
            }

            return section;
        }

        private Block BuildBullets(IEnumerable<string> items, Brush accent, List<HighlightRule> rules)
        {
            var list = new List
            {
                MarkerStyle = TextMarkerStyle.None,
                Margin = new Thickness(0, 2, 0, 12),
                Padding = new Thickness(0)
            };

            foreach (var it in items)
            {
                var p = new Paragraph { Margin = new Thickness(0, 0, 0, 4) };
                p.Inlines.Add(new Run("• ")
                {
                    FontWeight = FontWeights.SemiBold,
                    Foreground = accent
                });

                AddEmojiLeadAndHighlights(p.Inlines, it ?? "", rules, isTitle: false);
                list.ListItems.Add(new ListItem(p));
            }

            return list;
        }

        private Block BuildSteps(IEnumerable<(string num, string text)> steps, Brush accent, List<HighlightRule> rules)
        {
            var section = new Section { Margin = new Thickness(0, 4, 0, 14) };

            foreach (var (n, txt) in steps)
            {
                var p = new Paragraph
                {
                    Margin = new Thickness(0, 0, 0, 6)
                };

                p.Inlines.Add(new Run($"{n}. ")
                {
                    FontWeight = FontWeights.SemiBold,
                    Foreground = accent
                });

                AddEmojiLeadAndHighlights(p.Inlines, txt ?? "", rules, isTitle: false);
                section.Blocks.Add(p);
            }

            return section;
        }

        // ===== Emoji + Highlight helpers =====

        private void AddEmojiLeadAndHighlights(InlineCollection inlines, string lineText, List<HighlightRule> rules, bool isTitle)
        {
            if (inlines == null) return;

            var s = (lineText ?? "").TrimStart();
            if (s.Length == 0) return;

            var te = StringInfo.GetNextTextElement(s, 0);
            var rest = s.Substring(te.Length);

            var emojiBrush = EmojiBrush(te);
            if (emojiBrush != null)
            {
                inlines.Add(new Run(te + " ")
                {
                    Foreground = emojiBrush,
                    FontWeight = FontWeights.SemiBold,
                    FontSize = isTitle ? 24 : 16.2
                });

                var body = rest.TrimStart();
                if (body.Length > 0)
                {
                    if (isTitle)
                        inlines.Add(new Run(body) { FontWeight = FontWeights.SemiBold });
                    else
                        AddTextWithHighlights(inlines, body, rules);
                }
                return;
            }

            if (isTitle)
            {
                inlines.Add(new Run(lineText) { FontWeight = FontWeights.SemiBold });
                return;
            }

            AddTextWithHighlights(inlines, lineText, rules);
        }

        private Brush? EmojiBrush(string emoji)
        {
            return emoji switch
            {
                "📘" => TryBrush("HelpBlueBrush", Brushes.SteelBlue),
                "⚡" => TryBrush("HelpOrangeBrush", Brushes.DarkOrange),
                "❓" => TryBrush("HelpPurpleBrush", Brushes.MediumPurple),
                "✅" => TryBrush("HelpGreenBrush", Brushes.SeaGreen),
                "🧩" => TryBrush("HelpTealBrush", Brushes.Teal),
                "🔄" => TryBrush("HelpPurpleBrush", Brushes.MediumPurple),
                "💡" => TryBrush("HelpGreenBrush", Brushes.SeaGreen),
                "🔧" => TryBrush("HelpBlueBrush", Brushes.SteelBlue),
                _ => null
            };
        }

        private void AddTextWithHighlights(InlineCollection inlines, string? text, List<HighlightRule> rules)
        {
            if (inlines == null) return;

            var s = text ?? "";
            if (s.Length == 0)
            {
                inlines.Add(new Run(""));
                return;
            }

            int pos = 0;

            while (pos < s.Length)
            {
                var link = FindNextLink(s, pos);

                if (link == null)
                {
                    AddTextWithHighlightsPlain(inlines, s.Substring(pos), rules);
                    break;
                }

                if (link.Value.Index > pos)
                    AddTextWithHighlightsPlain(inlines, s.Substring(pos, link.Value.Index - pos), rules);

                var visibleText = s.Substring(link.Value.Index, link.Value.Length);

                var hyperlink = new Hyperlink(new Run(visibleText))
                {
                    NavigateUri = new Uri(link.Value.Uri),
                    Foreground = TryBrush("HelpBlueBrush", Brushes.SteelBlue),
                    TextDecorations = TextDecorations.Underline
                };

                hyperlink.RequestNavigate += HelpLink_RequestNavigate;
                inlines.Add(hyperlink);

                pos = link.Value.Index + link.Value.Length;
            }
        }

        private void AddTextWithHighlightsPlain(InlineCollection inlines, string text, List<HighlightRule> rules)
        {
            int pos = 0;

            while (pos < text.Length)
            {
                MatchHit? best = null;

                foreach (var r in rules)
                {
                    int idx = text.IndexOf(r.Token, pos, StringComparison.OrdinalIgnoreCase);
                    if (idx < 0) continue;

                    var hit = new MatchHit(idx, r.Token.Length, r);

                    if (best == null
                        || hit.Index < best.Value.Index
                        || (hit.Index == best.Value.Index && hit.Length > best.Value.Length))
                    {
                        best = hit;
                    }
                }

                if (best == null)
                {
                    inlines.Add(new Run(text.Substring(pos)));
                    break;
                }

                if (best.Value.Index > pos)
                    inlines.Add(new Run(text.Substring(pos, best.Value.Index - pos)));

                var tokenText = text.Substring(best.Value.Index, best.Value.Length);

                var run = new Run(tokenText)
                {
                    Foreground = best.Value.Rule.Brush,
                    FontWeight = best.Value.Rule.Weight
                };

                if (best.Value.Rule.Underline)
                    run.TextDecorations = TextDecorations.Underline;

                inlines.Add(run);

                pos = best.Value.Index + best.Value.Length;
            }
        }

        private LinkHit? FindNextLink(string text, int startIndex)
        {
            var tail = text.Substring(startIndex);

            Match? bestMatch = null;
            string? bestUri = null;

            var urlMatch = Regex.Match(tail, @"https?://[^\s\)\]\}<>""']+", RegexOptions.IgnoreCase);
            if (urlMatch.Success)
            {
                bestMatch = urlMatch;
                bestUri = urlMatch.Value;
            }

            var emailMatch = Regex.Match(tail, @"(?<![\w.%+-])[\w.%+-]+@[\w.-]+\.[A-Za-z]{2,}(?![\w.-])", RegexOptions.IgnoreCase);
            if (emailMatch.Success &&
                (bestMatch == null || emailMatch.Index < bestMatch.Index))
            {
                bestMatch = emailMatch;
                bestUri = "mailto:" + emailMatch.Value;
            }

            if (bestMatch == null || string.IsNullOrWhiteSpace(bestUri))
                return null;

            var visible = bestMatch.Value;
            var uri = bestUri;

            while (visible.Length > 0 && ".,;:!?".Contains(visible[^1]))
            {
                visible = visible[..^1];
                uri = uri[..^1];
            }

            return new LinkHit(
                startIndex + bestMatch.Index,
                visible.Length,
                uri);
        }

        private void HelpLink_RequestNavigate(object sender, RequestNavigateEventArgs e)
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = e.Uri.AbsoluteUri,
                    UseShellExecute = true
                });
            }
            catch
            {
            }

            e.Handled = true;
        }

        private List<HighlightRule> BuildHighlightRules(Brush accent, Brush warn, Brush info)
        {
            var purple = TryBrush("HelpPurpleBrush", Brushes.MediumPurple);
            var teal = TryBrush("HelpTealBrush", Brushes.Teal);

            var list = new List<HighlightRule>
            {
                new("Amnesia User Helper", accent, FontWeights.SemiBold, underline: false),
                new("Amnezia VPN", accent, FontWeights.SemiBold, underline: false),
                new(".backup", purple, FontWeights.SemiBold, underline: false),
                new("backup-файл", purple, FontWeights.SemiBold, underline: false),
                new("backup file", purple, FontWeights.SemiBold, underline: false),
                new("ExceptApps", teal, FontWeights.SemiBold, underline: false),
                new("master-list", teal, FontWeights.SemiBold, underline: false),
                new("Kill Switch", warn, FontWeights.SemiBold, underline: false),
            };

            return list.OrderByDescending(x => x.Token.Length).ToList();
        }

        private readonly record struct MatchHit(int Index, int Length, HighlightRule Rule);
        private readonly record struct LinkHit(int Index, int Length, string Uri);
        private readonly record struct HelpNavState(string Tag, string Anchor);

        private sealed class HighlightRule
        {
            public string Token { get; }
            public Brush Brush { get; }
            public FontWeight Weight { get; }
            public bool Underline { get; }

            public HighlightRule(string token, Brush brush, FontWeight weight, bool underline)
            {
                Token = token ?? "";
                Brush = brush;
                Weight = weight;
                Underline = underline;
            }
        }

        private enum CalloutKind { Warning, Note, Tip }

        private static CalloutKind ClassifyImportant(string prefix, bool isEn)
        {
            prefix = (prefix ?? "").Trim().ToUpperInvariant();

            if (isEn)
            {
                if (prefix.StartsWith("WARNING") || prefix.StartsWith("IMPORTANT")) return CalloutKind.Warning;
                if (prefix.StartsWith("NOTE")) return CalloutKind.Note;
                return CalloutKind.Tip;
            }

            if (prefix.StartsWith("ВНИМАНИЕ") || prefix.StartsWith("ВАЖНО")) return CalloutKind.Warning;
            if (prefix.StartsWith("ПРИМЕЧАНИЕ")) return CalloutKind.Note;
            return CalloutKind.Tip;
        }

        private static string GetImportantPrefix(string t, bool isEn)
        {
            if (isEn)
            {
                foreach (var p in new[] { "IMPORTANT:", "NOTE:", "WARNING:", "TIP:" })
                    if (t.StartsWith(p, StringComparison.OrdinalIgnoreCase))
                        return p.TrimEnd(':');
                return "IMPORTANT";
            }

            foreach (var p in new[] { "ВАЖНО:", "ВНИМАНИЕ:", "ПРИМЕЧАНИЕ:", "СОВЕТ:" })
                if (t.StartsWith(p, StringComparison.OrdinalIgnoreCase))
                    return p.TrimEnd(':');

            return "ВАЖНО";
        }

        private static bool LooksLikeTopTitle(string t)
        {
            if (t.Length > 90) return false;
            if (t.StartsWith("⚡") || t.StartsWith("📘") || t.StartsWith("❓") || t.StartsWith("🧩") || t.StartsWith("✅") || t.StartsWith("🔄"))
                return true;

            if (t.Contains("FAQ", StringComparison.OrdinalIgnoreCase) && t.Length <= 70)
                return true;

            return false;
        }

        private static bool IsRuler(string t)
        {
            if (t.Length < 6) return false;
            return t.All(ch => ch == '─' || ch == '-' || ch == '_');
        }

        private static bool IsBullet(string t, out string text)
        {
            text = t;
            if (t.StartsWith("•"))
            {
                text = t.Substring(1).Trim();
                return true;
            }
            if (t.StartsWith("- "))
            {
                text = t.Substring(2).Trim();
                return true;
            }
            return false;
        }

        private static bool IsNumbered(string t, out string num, out string text)
        {
            num = "";
            text = t;

            int i = 0;
            while (i < t.Length && char.IsDigit(t[i])) i++;
            if (i == 0) return false;
            if (i >= t.Length || t[i] != '.') return false;

            num = t.Substring(0, i);
            text = t.Substring(i + 1).Trim();
            return text.Length > 0;
        }

        private static bool StartsWithImportant(string t, bool isEn)
        {
            if (isEn)
                return t.StartsWith("IMPORTANT:", StringComparison.OrdinalIgnoreCase)
                    || t.StartsWith("NOTE:", StringComparison.OrdinalIgnoreCase)
                    || t.StartsWith("WARNING:", StringComparison.OrdinalIgnoreCase)
                    || t.StartsWith("TIP:", StringComparison.OrdinalIgnoreCase);

            return t.StartsWith("ВАЖНО:", StringComparison.OrdinalIgnoreCase)
                || t.StartsWith("ВНИМАНИЕ:", StringComparison.OrdinalIgnoreCase)
                || t.StartsWith("ПРИМЕЧАНИЕ:", StringComparison.OrdinalIgnoreCase)
                || t.StartsWith("СОВЕТ:", StringComparison.OrdinalIgnoreCase);
        }

        private static string RemoveImportantPrefix(string t, bool isEn)
        {
            if (isEn)
            {
                foreach (var p in new[] { "IMPORTANT:", "NOTE:", "WARNING:", "TIP:" })
                    if (t.StartsWith(p, StringComparison.OrdinalIgnoreCase))
                        return t.Substring(p.Length);
                return t;
            }

            foreach (var p in new[] { "ВАЖНО:", "ВНИМАНИЕ:", "ПРИМЕЧАНИЕ:", "СОВЕТ:" })
                if (t.StartsWith(p, StringComparison.OrdinalIgnoreCase))
                    return t.Substring(p.Length);

            return t;
        }

        private Brush TryBrush(string key, Brush fallback)
        {
            try
            {
                if (FindResource(key) is Brush b) return b;
            }
            catch { }
            return fallback;
        }

        private sealed class HelpDef
        {
            public string RuTitle { get; }
            public string EnTitle { get; }
            public IReadOnlyList<string> Keys { get; }
            public IReadOnlyList<string> Aliases { get; }

            public HelpDef(string ruTitle, string enTitle, IEnumerable<string> keys, IEnumerable<string> aliases)
            {
                RuTitle = ruTitle;
                EnTitle = enTitle;
                Keys = keys.ToList();
                Aliases = aliases.ToList();
            }
        }
    }
}