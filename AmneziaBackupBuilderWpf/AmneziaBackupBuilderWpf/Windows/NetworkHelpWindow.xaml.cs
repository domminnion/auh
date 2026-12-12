using System;
using System.Windows;
using AmneziaBackupBuilderWpf.Localization;
using AmneziaBackupBuilderWpf.ViewModels;

namespace AmneziaBackupBuilderWpf.Windows
{
    public partial class NetworkHelpWindow : Window
    {
        private readonly Vm _vm;

        public NetworkHelpWindow(Vm vm)
        {
            InitializeComponent();
            _vm = vm;
            DataContext = _vm;
        }

        private async void FixLocalNow_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var res = MessageBox.Show(
                    Loc.T("L_FixLocalWarn"),
                    Loc.T("L_MsgConfirm"),
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);

                if (res != MessageBoxResult.Yes)
                    return;

                await _vm.FixLocalNowAsync();

                MessageBox.Show(
                    Loc.T("L_FixLocalApplied"),
                    Loc.T("L_MsgOk"),
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    ex.Message,
                    Loc.T("L_MsgError"),
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private async void UndoFixLocalNow_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                await _vm.UndoLocalNowAsync();

                MessageBox.Show(
                    Loc.T("L_FixLocalRestored"),
                    Loc.T("L_MsgOk"),
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    ex.Message,
                    Loc.T("L_MsgError"),
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private async void RestoreInternet_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var res = MessageBox.Show(
                    Loc.T("L_RestoreInternetWarn"),
                    Loc.T("L_MsgConfirm"),
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);

                if (res != MessageBoxResult.Yes)
                    return;

                var result = await _vm.RestoreInternetAsync();

                string msg;
                if (string.IsNullOrWhiteSpace(result) || result == "OK")
                {
                    msg = Loc.T("L_RestoreInternetNothing");
                }
                else
                {
                    msg = Loc.TF("L_RestoreInternetDoneFmt", Environment.NewLine, result);
                }

                MessageBox.Show(
                    msg,
                    Loc.T("L_MsgOk"),
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    ex.Message,
                    Loc.T("L_MsgError"),
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}