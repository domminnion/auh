using System.Collections.ObjectModel;
using System.ComponentModel;
using AmneziaBackupBuilderWpf.Localization;
using AmneziaBackupBuilderWpf.Models;
using AmneziaBackupBuilderWpf.Services;

namespace AmneziaBackupBuilderWpf.ViewModels
{
    public sealed class HelpVm : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        public ObservableCollection<HelpNavItem> Sections { get; } = new();

        private HelpNavItem? _selectedSection;
        public HelpNavItem? SelectedSection
        {
            get => _selectedSection;
            set
            {
                if (_selectedSection == value) return;
                _selectedSection = value;
                OnChanged(nameof(SelectedSection));
                RefreshContent();
            }
        }

        private string _contentText = "";
        public string ContentText
        {
            get => _contentText;
            private set { _contentText = value; OnChanged(nameof(ContentText)); }
        }

        public HelpVm(HelpSection? initial = null)
        {
            BuildSections();

            // initial selection
            SelectedSection = initial == null ? Sections[0] : FindBySection(initial.Value) ?? Sections[0];
        }

        /// <summary>
        /// Called on language change. Because HelpNavItem.Title is init-only in your project,
        /// we rebuild the collection instead of mutating Title.
        /// </summary>
        public void RefreshLocalizedTitles()
        {
            var keep = SelectedSection?.Section;

            BuildSections();

            if (keep != null)
                SelectedSection = FindBySection(keep.Value) ?? Sections[0];
            else
                SelectedSection = Sections[0];

            RefreshContent();
        }

        private void BuildSections()
        {
            Sections.Clear();

            Sections.Add(new HelpNavItem { Section = HelpSection.About, Title = Loc.T("L_HelpAbout") });
            Sections.Add(new HelpNavItem { Section = HelpSection.QuickStart, Title = Loc.T("L_HelpQuickStart") });
            Sections.Add(new HelpNavItem { Section = HelpSection.Solutions, Title = Loc.T("L_HelpSolutions") });
            Sections.Add(new HelpNavItem { Section = HelpSection.Faq, Title = Loc.T("L_HelpFaq") });

            OnChanged(nameof(Sections));
        }

        private HelpNavItem? FindBySection(HelpSection section)
        {
            foreach (var it in Sections)
                if (it.Section == section)
                    return it;
            return null;
        }

        private void RefreshContent()
        {
            if (SelectedSection == null)
            {
                ContentText = "";
                return;
            }

            ContentText = HelpContentStore.Instance.Load(SelectedSection.Section);
        }

        private void OnChanged(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
