using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using AmneziaBackupBuilderWpf.Localization;
using AmneziaBackupBuilderWpf.ViewModels;

namespace AmneziaBackupBuilderWpf.Windows
{
    public partial class VpnAppsDialog : Window
    {
        private readonly Vm _vm;

        public ObservableCollection<string> Items { get; } = new();

        public string HeaderText
        {
            get
            {
                var n = Items.Count;
                if (n == 0) return Loc.T("L_VpnSummaryZero");
                return Loc.TF("L_VpnSummaryFormat", n, string.Join(", ", Items.Take(5)));
            }
        }

        public VpnAppsDialog(Vm vm)
        {
            InitializeComponent();
            _vm = vm;

            var lines = (_vm.VpnAppsAllList ?? "")
                .Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries)
                .Select(x => x.Trim())
                .Where(x => x.Length > 0)
                .ToList();

            foreach (var s in lines)
                Items.Add(s);

            DataContext = this;

            // initial state
            UpdateApplyToFilterEnabled();
        }

        // For COPY: if nothing selected => copy all
        private List<string> GetSelectedOrAll()
        {
            if (AppsList.SelectedItems.Count > 0)
                return AppsList.SelectedItems.OfType<string>().ToList();

            return Items.ToList();
        }

        // For APPLY: строго только выбранные элементы (иначе — пусто)
        private List<string> GetSelectedOnly()
        {
            return AppsList.SelectedItems.OfType<string>()
                .Select(x => (x ?? "").Trim())
                .Where(x => x.Length > 0)
                .ToList();
        }

        private string ToFilterTokens(IEnumerable<string> names)
        {
            // В фильтр — токены через пробел, в нижнем регистре
            return string.Join(" ", names.Select(x => x.Trim().ToLowerInvariant()).Where(x => x.Length > 0));
        }

        private string ToClipboardLines(IEnumerable<string> names)
        {
            // В буфер — по одной строке, как есть (имена без .exe)
            return string.Join(Environment.NewLine, names.Select(x => x.Trim()).Where(x => x.Length > 0));
        }

        private void UpdateApplyToFilterEnabled()
        {
            // Disabled если:
            // - список пуст
            // - нет выбранного элемента
            // - выбранная строка пустая
            var hasItems = Items.Count > 0;
            var hasSelection = AppsList.SelectedItems.Count > 0;
            var hasNonEmptySelected = GetSelectedOnly().Count > 0;

            ApplyToFilterButton.IsEnabled = hasItems && hasSelection && hasNonEmptySelected;
        }

        private void AppsList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateApplyToFilterEnabled();
        }

        private void Copy_Click(object sender, RoutedEventArgs e)
        {
            var selected = GetSelectedOrAll();
            var text = ToClipboardLines(selected);

            Clipboard.SetText(text);
            MessageBox.Show(Loc.T("L_Copied"), Loc.T("L_MsgOk"),
                MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void ApplyToFilter_Click(object sender, RoutedEventArgs e)
        {
            // Защита от "массовой вставки": только выбранные
            var selected = GetSelectedOnly();
            if (selected.Count == 0)
            {
                UpdateApplyToFilterEnabled();
                return;
            }

            _vm.FilterText = ToFilterTokens(selected);
        }

        private void AppsList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            // двойной клик по одному элементу — вставляем именно его
            if (AppsList.SelectedItem is not string one) return;

            one = (one ?? "").Trim();
            if (one.Length == 0) return;

            _vm.FilterText = ToFilterTokens(new[] { one });
        }

        private void Close_Click(object sender, RoutedEventArgs e) => Close();
    }
}