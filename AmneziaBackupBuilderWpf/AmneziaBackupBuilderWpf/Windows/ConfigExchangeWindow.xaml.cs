using Microsoft.Win32;
using System;
using System.Windows;
using AmneziaBackupBuilderWpf.Localization;
using AmneziaBackupBuilderWpf.ViewModels;

namespace AmneziaBackupBuilderWpf.Windows
{
    public partial class ConfigExchangeWindow : Window
    {
        private readonly ConfigExchangeVm _vm = new();

        public ConfigExchangeWindow()
        {
            InitializeComponent();
            DataContext = _vm;
            _vm.StatusText = Loc.T("L_ConfigExchangeStatusReady");
        }

        private void SelectBackupForTemplate_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Title = Loc.T("L_DlgSelectBackupTitle"),
                Filter = Loc.T("L_DlgBackupFilter")
            };
            if (dlg.ShowDialog() == true)
                _vm.SelectBackupForTemplate(dlg.FileName);
        }

        private void CreateTemplate_Click(object sender, RoutedEventArgs e)
        {
            try { _vm.CreateTemplate(); }
            catch (Exception ex) { MessageBox.Show(ex.Message, Loc.T("L_MsgError"), MessageBoxButton.OK, MessageBoxImage.Error); }
        }

        private void SaveTemplate_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new SaveFileDialog
            {
                Title = Loc.T("L_ConfigExchangeSaveTemplateTitle"),
                Filter = Loc.T("L_ConfigExchangeTemplateFilter"),
                FileName = $"AUH.template_{DateTime.Now:yyyyMMdd_HHmmss}.template.backup"
            };
            if (dlg.ShowDialog() == true)
            {
                try { _vm.SaveTemplate(dlg.FileName); }
                catch (Exception ex) { MessageBox.Show(ex.Message, Loc.T("L_MsgError"), MessageBoxButton.OK, MessageBoxImage.Error); }
            }
        }

        private void SelectTemplate_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Title = Loc.T("L_ConfigExchangeSelectTemplateTitle"),
                Filter = Loc.T("L_ConfigExchangeTemplateFilter")
            };
            if (dlg.ShowDialog() == true)
                _vm.SelectTemplate(dlg.FileName);
        }

        private void SelectMyBackupForApply_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Title = Loc.T("L_DlgSelectBackupTitle"),
                Filter = Loc.T("L_DlgBackupFilter")
            };
            if (dlg.ShowDialog() == true)
                _vm.SelectMyBackupForApply(dlg.FileName);
        }

        private void BuildWorkingBackup_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new SaveFileDialog
            {
                Title = Loc.T("L_ConfigExchangeSaveBuiltTitle"),
                Filter = Loc.T("L_DlgBackupSaveFilter"),
                FileName = $"AUH.built_{DateTime.Now:yyyyMMdd_HHmmss}.backup"
            };
            if (dlg.ShowDialog() == true)
            {
                try { _vm.BuildWorkingBackup(dlg.FileName); }
                catch (Exception ex) { MessageBox.Show(ex.Message, Loc.T("L_MsgError"), MessageBoxButton.OK, MessageBoxImage.Error); }
            }
        }

        private void Close_Click(object sender, RoutedEventArgs e) => Close();
    }
}
