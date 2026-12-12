// ====== MainWindow.xaml.cs (LOCALIZED) ======
using Microsoft.Win32;
using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Navigation;
using AmneziaBackupBuilderWpf.Localization;
using AmneziaBackupBuilderWpf.ViewModels;
using AmneziaBackupBuilderWpf.Windows;

namespace AmneziaBackupBuilderWpf
{
    public partial class MainWindow : Window
    {
        private readonly Vm _vm = new();

        private bool _closingAfterUndo;

        public MainWindow()
        {
            InitializeComponent();
            DataContext = _vm;
            _vm.InitCollectionView();

            Loc.Instance.SetLang("ru");

            Loaded += (_, __) =>
            {
                TryAttachBackupColumnContextMenu();
            };
        }

        private void Copyright_RequestNavigate(object sender, RequestNavigateEventArgs e)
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

        private void TryAttachBackupColumnContextMenu()
        {
            var dg = FindVisualChild<DataGrid>(this);
            if (dg == null) return;

            if (dg.Resources.Contains("BackupColumnContextMenu"))
                return;

            var menu = BuildBackupColumnMenu(dg);
            dg.Resources.Add("BackupColumnContextMenu", menu);

            dg.PreviewMouseRightButtonDown += DataGrid_PreviewMouseRightButtonDown;
        }

        private ContextMenu BuildBackupColumnMenu(DataGrid dg)
        {
            var cm = new ContextMenu();

            var miHint = new MenuItem
            {
                IsEnabled = false,
                StaysOpenOnClick = true
            };
            miHint.SetBinding(HeaderedItemsControl.HeaderProperty, new System.Windows.Data.Binding
            {
                Source = Loc.Instance,
                Path = new PropertyPath("[L_InBackupHintShort]")
            });
            cm.Items.Add(miHint);

            cm.Items.Add(new Separator());

            var miToggle = new MenuItem();
            miToggle.SetBinding(HeaderedItemsControl.HeaderProperty, new System.Windows.Data.Binding
            {
                Source = Loc.Instance,
                Path = new PropertyPath("[L_CmToggle]")
            });
            miToggle.Click += (_, __) =>
            {
                if (dg.SelectedItem is Models.RowItem row)
                    _vm.ToggleBackupVpnForItem(row);
            };
            cm.Items.Add(miToggle);

            cm.Items.Add(new Separator());

            var miViaVpn = new MenuItem();
            miViaVpn.SetBinding(HeaderedItemsControl.HeaderProperty, new System.Windows.Data.Binding
            {
                Source = Loc.Instance,
                Path = new PropertyPath("[L_CmSetViaVpn]")
            });
            miViaVpn.Click += (_, __) =>
            {
                if (dg.SelectedItem is Models.RowItem row)
                    _vm.SetBackupVpnForItem(row, viaVpn: true);
            };
            cm.Items.Add(miViaVpn);

            var miBypass = new MenuItem();
            miBypass.SetBinding(HeaderedItemsControl.HeaderProperty, new System.Windows.Data.Binding
            {
                Source = Loc.Instance,
                Path = new PropertyPath("[L_CmSetBypass]")
            });
            miBypass.Click += (_, __) =>
            {
                if (dg.SelectedItem is Models.RowItem row)
                    _vm.SetBackupVpnForItem(row, viaVpn: false);
            };
            cm.Items.Add(miBypass);

            cm.Items.Add(new Separator());

            var miRevertRow = new MenuItem();
            miRevertRow.SetBinding(HeaderedItemsControl.HeaderProperty, new System.Windows.Data.Binding
            {
                Source = Loc.Instance,
                Path = new PropertyPath("[L_CmRevertRow]")
            });
            miRevertRow.Click += (_, __) =>
            {
                if (dg.SelectedItem is Models.RowItem row)
                    _vm.RevertBackupChangesForItem(row);
            };
            cm.Items.Add(miRevertRow);

            var miRevertAll = new MenuItem();
            miRevertAll.SetBinding(HeaderedItemsControl.HeaderProperty, new System.Windows.Data.Binding
            {
                Source = Loc.Instance,
                Path = new PropertyPath("[L_CmRevertAll]")
            });
            miRevertAll.Click += (_, __) => _vm.RevertAllBackupChanges();
            cm.Items.Add(miRevertAll);

            cm.Items.Add(new Separator());

            var miSaveEditsToLoaded = new MenuItem();
            miSaveEditsToLoaded.SetBinding(HeaderedItemsControl.HeaderProperty, new System.Windows.Data.Binding
            {
                Source = Loc.Instance,
                Path = new PropertyPath("[L_CmSaveEditsToLoaded]")
            });
            miSaveEditsToLoaded.Click += (_, __) =>
            {
                try
                {
                    _vm.SaveEditedBackupToLoadedFile();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, Loc.T("L_MsgError"),
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            };
            cm.Items.Add(miSaveEditsToLoaded);

            var miSaveEditsAs = new MenuItem();
            miSaveEditsAs.SetBinding(HeaderedItemsControl.HeaderProperty, new System.Windows.Data.Binding
            {
                Source = Loc.Instance,
                Path = new PropertyPath("[L_CmSaveEditsAs]")
            });
            miSaveEditsAs.Click += (_, __) =>
            {
                try
                {
                    var dlg = new SaveFileDialog
                    {
                        Title = Loc.T("L_DlgSaveEditedBackupTitle"),
                        Filter = Loc.T("L_DlgBackupSaveFilter"),
                        FileName = $"AmneziaVPN.edited_{DateTime.Now:yyyyMMdd_HHmmss}.backup"
                    };

                    if (dlg.ShowDialog() == true)
                        _vm.SaveEditedBackupTo(dlg.FileName);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, Loc.T("L_MsgError"),
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            };
            cm.Items.Add(miSaveEditsAs);

            cm.Opened += (_, __) =>
            {
                var row = dg.SelectedItem as Models.RowItem;
                var hasSel = row is not null;
                var canEdit = _vm.CanEditBackup;
                var shouldSave = _vm.IsDirty || _vm.HasProtectedBackupExclusions;

                miToggle.IsEnabled = canEdit && row is not null && (row.CanChangeRouting || row.InBackupExcept);
                miViaVpn.IsEnabled = canEdit && hasSel;
                miBypass.IsEnabled = canEdit && row?.CanChangeRouting == true;
                miRevertRow.IsEnabled = canEdit && hasSel;
                miRevertAll.IsEnabled = canEdit;

                miSaveEditsAs.IsEnabled = canEdit && shouldSave;
                miSaveEditsToLoaded.IsEnabled = _vm.CanSaveEditedToLoadedFile && shouldSave;
            };

            return cm;
        }

        private void DataGrid_PreviewMouseRightButtonDown(object sender, MouseButtonEventArgs e)
        {
            var dg = (DataGrid)sender;

            var cell = FindParent<DataGridCell>(e.OriginalSource as DependencyObject);
            if (cell == null) return;

            var row = FindParent<DataGridRow>(cell);
            if (row != null)
            {
                dg.SelectedItem = row.Item;
                dg.CurrentCell = new DataGridCellInfo(row.Item, cell.Column);
            }

            bool isBackupColumn = cell.Column.DisplayIndex == 3;
            if (!isBackupColumn)
                return;

            if (dg.Resources["BackupColumnContextMenu"] is ContextMenu cm)
            {
                cm.PlacementTarget = cell;
                cm.IsOpen = true;
                e.Handled = true;
            }
        }

        private void LoadBackup_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Title = Loc.T("L_DlgSelectBackupTitle"),
                Filter = Loc.T("L_DlgBackupFilter")
            };

            if (dlg.ShowDialog() != true)
                return;

            try
            {
                _vm.LoadBackup(dlg.FileName);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, Loc.T("L_MsgError"),
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadMaster_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Title = Loc.T("L_DlgSelectMasterTitle"),
                Filter = Loc.T("L_DlgMasterFilter")
            };

            if (dlg.ShowDialog() != true)
                return;

            try
            {
                _vm.LoadMasterList(dlg.FileName);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, Loc.T("L_MsgError"),
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ClearList_Click(object sender, RoutedEventArgs e) => _vm.ClearList();

        private async void ScanSystem_Click(object sender, RoutedEventArgs e)
        {
            var mode = MessageBox.Show(
                "Сканировать весь системный диск?\n\nДа — весь системный диск\nНет — выбрать конкретную папку\nОтмена — ничего не делать",
                Loc.T("L_MsgConfirm"),
                MessageBoxButton.YesNoCancel,
                MessageBoxImage.Question);

            if (mode == MessageBoxResult.Cancel)
                return;

            if (mode == MessageBoxResult.Yes)
            {
                await _vm.ScanSystemAsync();
                return;
            }

            var dlg = new OpenFolderDialog
            {
                Title = "Выберите папку для сканирования"
            };

            if (dlg.ShowDialog() != true)
                return;

            if (string.IsNullOrWhiteSpace(dlg.FolderName))
                return;

            await _vm.ScanSystemAsync(dlg.FolderName);
        }

        private void SaveBackup_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                _vm.RequireReady();

                var dlg = new SaveFileDialog
                {
                    Title = Loc.T("L_DlgSaveBackupTitle"),
                    Filter = Loc.T("L_DlgBackupSaveFilter"),
                    FileName = $"AmneziaVPN.generated_{DateTime.Now:yyyyMMdd_HHmmss}.backup"
                };

                if (dlg.ShowDialog() == true)
                {
                    int omitted = _vm.SaveGeneratedBackup(dlg.FileName);
                    var message = Loc.T("L_MsgBackupSaved");
                    if (omitted > 0)
                        message += "\n\n" + Loc.TF("L_BackupProtectionApplied", omitted);

                    MessageBox.Show(message, Loc.T("L_MsgOk"),
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, Loc.T("L_MsgError"),
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void MarkVpnOnly_Click(object sender, RoutedEventArgs e) => _vm.MarkSelectedVpnOnly(this, true);

        private void MarkBypass_Click(object sender, RoutedEventArgs e) => _vm.MarkSelectedVpnOnly(this, false);

        private void PresetEdge_Click(object sender, RoutedEventArgs e) => _vm.ApplyEdgeChatGptPreset();

        private void PresetChrome_Click(object sender, RoutedEventArgs e) => _vm.ApplyChromePreset();

        private void PresetOpera_Click(object sender, RoutedEventArgs e) => _vm.ApplyOperaPreset();

        private void PresetDiscord_Click(object sender, RoutedEventArgs e) => _vm.ApplyDiscordPreset();

        private void PresetFirefox_Click(object sender, RoutedEventArgs e) => _vm.ApplyFirefoxPreset();

        private void PresetYandex_Click(object sender, RoutedEventArgs e) => _vm.ApplyYandexPreset();

        private void SelectAllVpn_Click(object sender, RoutedEventArgs e) => _vm.SelectAllVpnOnly();

        private void SelectNoneVpn_Click(object sender, RoutedEventArgs e) => _vm.SelectNoneVpnOnly();

        private void ReverseVpnMarks_Click(object sender, RoutedEventArgs e) => _vm.ReverseVpnMarks();

        private void ClearFilter_Click(object sender, RoutedEventArgs e) => _vm.FilterText = "";

        private void ToggleShowMarked_Click(object sender, RoutedEventArgs e) => _vm.ToggleShowMarkedOnly();

        private void OpenVpnApps_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new VpnAppsDialog(_vm) { Owner = this };
            dlg.ShowDialog();
        }

        private void ConfigExchange_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new ConfigExchangeWindow { Owner = this };
            dlg.ShowDialog();
        }

        private void NetworkHelp_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new NetworkHelpWindow(_vm) { Owner = this };
            dlg.ShowDialog();
        }

        private void Language_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (sender is not ComboBox cb) return;
            if (cb.SelectedItem is not ComboBoxItem item) return;

            var tag = item.Tag?.ToString() ?? "ru";
            Loc.Instance.SetLang(tag);

            _vm.RefreshLocalizedTexts();
        }

        private void Help_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new HelpWindow { Owner = this };
            dlg.ShowDialog();
        }

        private async void Reset_Click(object sender, RoutedEventArgs e)
        {
            if (!_vm.CanReset)
                return;

            try
            {
                bool needConfirm = _vm.HasAnyResetRisk;

                ResetConfirmResult action = ResetConfirmResult.ResetWithoutSaving;

                if (needConfirm)
                {
                    var dlg = new ResetConfirmDialog(_vm.BuildResetConfirmLines())
                    {
                        Owner = this
                    };
                    var res = dlg.ShowDialog();

                    if (res != true)
                        return;

                    action = dlg.Result;
                    if (action == ResetConfirmResult.Cancel)
                        return;
                }

                if (action == ResetConfirmResult.SaveAndReset)
                {
                    if (_vm.IsDirty)
                    {
                        if (_vm.CanSaveEditedToLoadedFile)
                        {
                            _vm.SaveEditedBackupToLoadedFile();
                        }
                        else
                        {
                            var saveEdited = new SaveFileDialog
                            {
                                Title = Loc.T("L_DlgSaveEditedBackupTitle"),
                                Filter = Loc.T("L_DlgBackupSaveFilter"),
                                FileName = $"AmneziaVPN.edited_{DateTime.Now:yyyyMMdd_HHmmss}.backup"
                            };
                            if (saveEdited.ShowDialog() != true)
                                return;

                            _vm.SaveEditedBackupTo(saveEdited.FileName);
                        }
                    }

                    if (_vm.HasMarks)
                    {
                        var saveGen = new SaveFileDialog
                        {
                            Title = Loc.T("L_DlgSaveBackupTitle"),
                            Filter = Loc.T("L_DlgBackupSaveFilter"),
                            FileName = $"AmneziaVPN.generated_{DateTime.Now:yyyyMMdd_HHmmss}.backup"
                        };
                        if (saveGen.ShowDialog() != true)
                            return;

                        _vm.SaveGeneratedBackup(saveGen.FileName);
                    }
                }

                if (_vm.CanUndoLocalFix)
                {
                    await _vm.UndoLocalNowAsync();
                }

                _vm.ResetToInitialState();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, Loc.T("L_MsgError"),
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void Window_Closing(object? sender, CancelEventArgs e)
        {
            if (_closingAfterUndo)
                return;

            if (!_vm.CanUndoLocalFix)
                return;

            var res = MessageBox.Show(
                Loc.T("L_CloseWithLocalFixWarn"),
                Loc.T("L_MsgConfirm"),
                MessageBoxButton.YesNoCancel,
                MessageBoxImage.Warning);

            if (res == MessageBoxResult.Cancel)
            {
                e.Cancel = true;
                return;
            }

            if (res == MessageBoxResult.No)
            {
                return;
            }

            e.Cancel = true;

            try
            {
                await _vm.UndoLocalNowAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, Loc.T("L_MsgError"),
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            _closingAfterUndo = true;
            Close();
        }

        private static T? FindVisualChild<T>(DependencyObject parent) where T : DependencyObject
        {
            for (int i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(parent); i++)
            {
                var child = System.Windows.Media.VisualTreeHelper.GetChild(parent, i);
                if (child is T t) return t;
                var nested = FindVisualChild<T>(child);
                if (nested is not null) return nested;
            }
            return null;
        }

        private static T? FindParent<T>(DependencyObject? child) where T : DependencyObject
        {
            while (child != null)
            {
                if (child is T t) return t;
                child = System.Windows.Media.VisualTreeHelper.GetParent(child);
            }
            return null;
        }
    }
}
