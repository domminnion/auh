// ====== Vm.cs ======
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Data;
using System.Windows.Threading;
using AmneziaBackupBuilderWpf.Localization;
using AmneziaBackupBuilderWpf.Services;

namespace AmneziaBackupBuilderWpf.ViewModels
{
    public class Vm : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        private string _backupPath = "";
        public string BackupPath
        {
            get => _backupPath;
            set
            {
                _backupPath = value;
                OnChanged(nameof(BackupPath));
                OnResetStateChanged();
            }
        }

        private string _masterPath = "";
        public string MasterPath
        {
            get => _masterPath;
            set
            {
                _masterPath = value;
                OnChanged(nameof(MasterPath));
                OnResetStateChanged();
            }
        }

        private string _scanStatus = "";
        public string ScanStatus
        {
            get => _scanStatus;
            set
            {
                _scanStatus = value;
                OnChanged(nameof(ScanStatus));
            }
        }

        private bool _isScanning;
        public bool IsScanning
        {
            get => _isScanning;
            set
            {
                _isScanning = value;
                OnChanged(nameof(IsScanning));
                OnChanged(nameof(IsNotScanning));
                OnChanged(nameof(CanScan));
                OnChanged(nameof(CanLoadMaster));
                OnChanged(nameof(CanEditBackup));
                OnChanged(nameof(CanSaveEditedToLoadedFile));
                OnChanged(nameof(CanLoadBackup));
                OnResetStateChanged();
            }
        }

        public bool IsNotScanning => !IsScanning;

        // BACKUP state
        private JsonObject? _backupJson;

        // путь загруженного backup (для "Save edits to loaded file")
        private string _loadedBackupPath = "";

        // Conf/ExceptApps => BYPASS VPN paths
        private HashSet<string> _backupExceptPaths = new(StringComparer.OrdinalIgnoreCase);

        public bool HasBackup => _backupJson is not null;

        // UI gating
        public bool CanScan => HasBackup && IsNotScanning;
        public bool CanLoadMaster => HasBackup && IsNotScanning;
        public bool CanEditBackup => HasBackup && IsNotScanning;
        public bool CanSaveEditedToLoadedFile => CanEditBackup && !string.IsNullOrWhiteSpace(_loadedBackupPath);

        // Load/Replace backup button text
        public string LoadBackupButtonText => HasBackup ? Loc.T("L_ReplaceBackup") : Loc.T("L_LoadBackup");

        // ==========================================================
        // Replace policy:
        // - FilterText / ShowMarkedOnly must NOT block Replace
        // - Replace blocked only by:
        //   WorkLeftStarted (real left work) OR IsDirty (right edits)
        // ==========================================================

        private bool _workLeftStarted;
        public bool WorkLeftStarted
        {
            get => _workLeftStarted;
            private set
            {
                if (_workLeftStarted == value) return;
                _workLeftStarted = value;
                OnChanged(nameof(WorkLeftStarted));
                OnChanged(nameof(CanLoadBackup));
                OnResetStateChanged();
            }
        }

        public bool CanLoadBackup => IsNotScanning && !WorkLeftStarted && !IsDirty;

        private void MarkLeftWorkStarted()
        {
            if (!WorkLeftStarted)
                WorkLeftStarted = true;
        }

        // Dirty + toast
        private bool _isDirty;
        public bool IsDirty
        {
            get => _isDirty;
            private set
            {
                if (_isDirty == value) return;
                _isDirty = value;
                OnChanged(nameof(IsDirty));
                OnChanged(nameof(DirtyText));
                OnChanged(nameof(CanLoadBackup));
                OnResetStateChanged();
            }
        }

        public string DirtyText => IsDirty ? Loc.T("L_UnsavedChanges") : "";

        private string _toastText = "";
        public string ToastText
        {
            get => _toastText;
            private set
            {
                if (_toastText == value) return;
                _toastText = value ?? "";
                OnChanged(nameof(ToastText));
                OnChanged(nameof(HasToast));
            }
        }

        public bool HasToast => !string.IsNullOrWhiteSpace(ToastText);

        private DispatcherTimer? _toastTimer;

        private void ShowToast(string text, int ms = 2500)
        {
            ToastText = text ?? "";

            _toastTimer?.Stop();
            _toastTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(ms) };
            _toastTimer.Tick += (_, __) =>
            {
                _toastTimer?.Stop();
                ToastText = "";
            };
            _toastTimer.Start();
        }

        private double _scanProgress;
        public double ScanProgress
        {
            get => _scanProgress;
            set
            {
                _scanProgress = value;
                OnChanged(nameof(ScanProgress));
            }
        }

        private string _filterText = "";
        public string FilterText
        {
            get => _filterText;
            set
            {
                _filterText = value ?? "";
                OnChanged(nameof(FilterText));
                RequestRefresh();
                RefreshDerivedTexts();
                OnResetStateChanged();
            }
        }

        private bool _showMarkedOnly;
        public bool ShowMarkedOnly
        {
            get => _showMarkedOnly;
            set
            {
                _showMarkedOnly = value;
                OnChanged(nameof(ShowMarkedOnly));
                OnChanged(nameof(ShowMarkedButtonText));
                RequestRefresh();
                RefreshDerivedTexts();
                OnResetStateChanged();
            }
        }

        public string ShowMarkedButtonText => ShowMarkedOnly ? Loc.T("L_ShowAll") : Loc.T("L_ShowMarked");

        public ObservableCollection<Models.RowItem> Items { get; } = new();
        public ICollectionView? View { get; private set; }
        public ICollectionView? ViewItems => View;

        public bool IsEmpty => Items.Count == 0;

        // ---- VPN summary ----
        private string _vpnSummaryText = "";
        public string VpnSummaryText
        {
            get => _vpnSummaryText;
            private set
            {
                _vpnSummaryText = value;
                OnChanged(nameof(VpnSummaryText));
            }
        }

        private bool _hasMoreVpnApps;
        public bool HasMoreVpnApps
        {
            get => _hasMoreVpnApps;
            private set
            {
                _hasMoreVpnApps = value;
                OnChanged(nameof(HasMoreVpnApps));
            }
        }

        private string _vpnAppsAllList = "";
        public string VpnAppsAllList
        {
            get => _vpnAppsAllList;
            private set
            {
                _vpnAppsAllList = value;
                OnChanged(nameof(VpnAppsAllList));
            }
        }

        // ---- Local fix state ----
        private bool _canUndoLocalFix;
        public bool CanUndoLocalFix
        {
            get => _canUndoLocalFix;
            private set
            {
                if (_canUndoLocalFix == value) return;
                _canUndoLocalFix = value;
                OnChanged(nameof(CanUndoLocalFix));
                OnChanged(nameof(CanApplyLocalFix));
                OnResetStateChanged();
            }
        }

        private bool _isLocalFixInProgress;
        public bool IsLocalFixInProgress
        {
            get => _isLocalFixInProgress;
            private set
            {
                if (_isLocalFixInProgress == value) return;
                _isLocalFixInProgress = value;
                OnChanged(nameof(IsLocalFixInProgress));
                OnChanged(nameof(CanApplyLocalFix));
                OnChanged(nameof(CanRestoreInternet));
                OnResetStateChanged();
            }
        }

        public bool CanApplyLocalFix => !CanUndoLocalFix && !IsLocalFixInProgress;
        public bool CanRestoreInternet => !IsLocalFixInProgress;

        private LocalNowBackup? _localNowBackup;

        // refresh coalescing
        private bool _refreshPending;

        // suppress handler while doing batch changes
        private bool _suppressRowItemHandling;

        public Vm()
        {
            if (string.IsNullOrWhiteSpace(_scanStatus))
                _scanStatus = Loc.T("L_StatusReady");

            Items.CollectionChanged += Items_CollectionChanged;
        }

        // =============================
        // RESET flags / API
        // =============================

        public bool HasMarks => Items.Any(x => x.CanChangeRouting && x.VpnOnly);
        public bool CanReverseVpnMarks => IsNotScanning && Items.Any(x => x.CanChangeRouting);
        public bool HasProtectedBackupExclusions => _backupExceptPaths.Any(GenerationProtection.IsProtectedPath);

        public bool HasAnyResetRisk => (IsDirty || HasMarks || CanUndoLocalFix);

        public bool HasAnythingToReset =>
            HasBackup
            || Items.Count > 0
            || !string.IsNullOrWhiteSpace(FilterText)
            || ShowMarkedOnly
            || ScanProgress > 0
            || !string.IsNullOrWhiteSpace(MasterPath)
            || HasMarks
            || IsDirty
            || CanUndoLocalFix
            || WorkLeftStarted;

        public bool CanReset => !IsScanning && HasAnythingToReset;

        private void OnResetStateChanged()
        {
            OnChanged(nameof(HasMarks));
            OnChanged(nameof(CanReverseVpnMarks));
            OnChanged(nameof(HasAnyResetRisk));
            OnChanged(nameof(HasAnythingToReset));
            OnChanged(nameof(CanReset));
            OnChanged(nameof(LoadBackupButtonText));
            OnChanged(nameof(CanLoadBackup));
        }

        public string[] BuildResetConfirmLines()
        {
            var lines = new List<string> { Loc.T("L_ResetLineBase") };

            if (IsDirty)
                lines.Add(Loc.T("L_ResetLineEdited"));

            if (HasMarks)
                lines.Add(Loc.T("L_ResetLineMarks"));

            if (CanUndoLocalFix)
                lines.Add(Loc.T("L_ResetLineLocalFix"));

            return lines.ToArray();
        }

        public void ResetToInitialState()
        {
            if (IsScanning) return;

            Items.Clear();
            MasterPath = "";
            FilterText = "";
            ShowMarkedOnly = false;

            ScanStatus = Loc.T("L_StatusReady");
            ScanProgress = 0;

            _backupJson = null;
            _loadedBackupPath = "";
            _backupExceptPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            BackupPath = "";

            VpnSummaryText = Loc.T("L_VpnSummaryZero");
            HasMoreVpnApps = false;
            VpnAppsAllList = "";

            IsDirty = false;
            WorkLeftStarted = false;
            ToastText = "";

            OnChanged(nameof(HasBackup));
            OnChanged(nameof(CanScan));
            OnChanged(nameof(CanLoadMaster));
            OnChanged(nameof(CanEditBackup));
            OnChanged(nameof(CanSaveEditedToLoadedFile));
            OnChanged(nameof(IsEmpty));
            OnChanged(nameof(CanLoadBackup));
            OnChanged(nameof(CanRestoreInternet));

            RequestRefresh();
            RefreshDerivedTexts();
            UpdateDirtyFromItems();
            OnResetStateChanged();
        }

        // =============================
        // Collection / row changes
        // =============================

        private void Items_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            if (e.OldItems != null)
                foreach (var it in e.OldItems.OfType<Models.RowItem>())
                    it.PropertyChanged -= RowItem_PropertyChanged;

            if (e.NewItems != null)
                foreach (var it in e.NewItems.OfType<Models.RowItem>())
                    it.PropertyChanged += RowItem_PropertyChanged;

            RefreshDerivedTexts();
            OnChanged(nameof(IsEmpty));
            UpdateDirtyFromItems();
            OnResetStateChanged();
        }

        private void RowItem_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (_suppressRowItemHandling)
                return;

            if (sender is not Models.RowItem)
                return;

            if (e.PropertyName == nameof(Models.RowItem.VpnOnly))
            {
                MarkLeftWorkStarted();
                RefreshDerivedTexts();
                OnResetStateChanged();
                return;
            }

            if (e.PropertyName == nameof(Models.RowItem.InBackupExcept) ||
                e.PropertyName == nameof(Models.RowItem.VpnInBackup) ||
                e.PropertyName == nameof(Models.RowItem.IsChangedFromBaseline))
            {
                RequestRefresh();
                UpdateDirtyFromItems();
                OnResetStateChanged();
            }
        }

        private void UpdateDirtyFromItems()
        {
            IsDirty = Items.Any(x => x.IsChangedFromBaseline);
        }

        public void RefreshLocalizedTexts()
        {
            OnChanged(nameof(ShowMarkedButtonText));
            OnChanged(nameof(DirtyText));
            OnChanged(nameof(LoadBackupButtonText));
            OnChanged(nameof(CanRestoreInternet));
            OnResetStateChanged();

            RefreshDerivedTexts();

            if (!IsScanning && IsScanStatusReadyLike(ScanStatus))
                ScanStatus = Loc.T("L_StatusReady");
        }

        private static bool IsScanStatusReadyLike(string s)
        {
            s = (s ?? "").Trim();
            if (s.Length == 0) return true;

            return s.Equals("Ready", StringComparison.OrdinalIgnoreCase)
                || s.Equals("Готово", StringComparison.OrdinalIgnoreCase)
                || s.Equals("Готов", StringComparison.OrdinalIgnoreCase)
                || s.Equals("Готово.", StringComparison.OrdinalIgnoreCase);
        }

        public void ToggleShowMarkedOnly() => ShowMarkedOnly = !ShowMarkedOnly;

        public void InitCollectionView()
        {
            View = CollectionViewSource.GetDefaultView(Items);

            View.Filter = o =>
            {
                if (o is not Models.RowItem r) return false;

                if (ShowMarkedOnly && (!r.CanChangeRouting || !r.VpnOnly))
                    return false;

                var f = (FilterText ?? "").Trim();
                if (string.IsNullOrEmpty(f)) return true;

                f = f.ToLowerInvariant();
                var parts = f.Split(new[] { ' ', ',', '|', ';' }, StringSplitOptions.RemoveEmptyEntries);

                foreach (var p in parts)
                {
                    if ((r.ExeName ?? "").ToLowerInvariant().Contains(p) ||
                        (r.Path ?? "").ToLowerInvariant().Contains(p))
                        return true;
                }
                return false;
            };

            if (View is ListCollectionView lcv)
            {
                lcv.SortDescriptions.Clear();
                lcv.SortDescriptions.Add(new SortDescription(nameof(Models.RowItem.IsChangedFromBaseline), ListSortDirection.Descending));
                lcv.SortDescriptions.Add(new SortDescription(nameof(Models.RowItem.VpnInBackup), ListSortDirection.Descending));
                lcv.SortDescriptions.Add(new SortDescription(nameof(Models.RowItem.ExeName), ListSortDirection.Ascending));
                lcv.SortDescriptions.Add(new SortDescription(nameof(Models.RowItem.Path), ListSortDirection.Ascending));
            }

            RefreshDerivedTexts();
            OnChanged(nameof(IsEmpty));
            UpdateDirtyFromItems();
            OnResetStateChanged();
        }

        private void RequestRefresh()
        {
            if (View == null) return;
            if (_refreshPending) return;

            _refreshPending = true;
            Application.Current.Dispatcher.BeginInvoke(new Action(() =>
            {
                _refreshPending = false;
                try { View.Refresh(); }
                catch { }
            }), DispatcherPriority.Background);
        }

        // ==========================================================
        // BACKUP EDITING API (right column)
        // ==========================================================

        public void SetBackupVpnForItem(Models.RowItem it, bool viaVpn, bool showToast = true)
        {
            if (it == null) return;

            if (_backupJson is null)
            {
                if (showToast) ShowToast(Loc.T("L_ToastNeedBackup"));
                return;
            }

            if (!viaVpn && it.IsRoutingProtected)
            {
                if (showToast) ShowToast(Loc.T("L_DnsRoutingLocked"));
                return;
            }

            var canon = Canon(it.Path);

            _suppressRowItemHandling = true;
            try
            {
                if (viaVpn)
                {
                    _backupExceptPaths.Remove(canon);
                    it.InBackupExcept = false;
                    if (showToast) ShowToast(Loc.TF("L_ToastNowViaVpn", it.ExeName));
                }
                else
                {
                    _backupExceptPaths.Add(canon);
                    it.InBackupExcept = true;
                    if (showToast) ShowToast(Loc.TF("L_ToastNowBypass", it.ExeName));
                }
            }
            finally
            {
                _suppressRowItemHandling = false;
            }

            UpdateDirtyFromItems();
            RequestRefresh();
            OnResetStateChanged();
        }

        public void ToggleBackupVpnForItem(Models.RowItem it, bool showToast = true)
        {
            if (it == null) return;
            SetBackupVpnForItem(it, viaVpn: it.InBackupExcept, showToast: showToast);
        }

        public void RevertBackupChangesForItem(Models.RowItem it, bool showToast = true)
        {
            if (it == null) return;

            _suppressRowItemHandling = true;
            try
            {
                it.RevertToBaseline();

                var canon = Canon(it.Path);
                if (it.InBackupExcept) _backupExceptPaths.Add(canon);
                else _backupExceptPaths.Remove(canon);
            }
            finally
            {
                _suppressRowItemHandling = false;
            }

            if (showToast) ShowToast(Loc.T("L_ToastReverted"));
            UpdateDirtyFromItems();
            RequestRefresh();
            OnResetStateChanged();
        }

        public void RevertAllBackupChanges(bool showToast = true)
        {
            _suppressRowItemHandling = true;
            try
            {
                foreach (var it in Items)
                    it.RevertToBaseline();

                _backupExceptPaths = ReadBackupExceptPaths(_backupJson);
            }
            finally
            {
                _suppressRowItemHandling = false;
            }

            if (showToast) ShowToast(Loc.T("L_ToastAllReverted"));
            UpdateDirtyFromItems();
            RequestRefresh();
            OnResetStateChanged();
        }

        private static string? ReadExceptionPath(JsonNode? entry)
        {
            if (entry is not JsonObject app ||
                app["appPath"] is not JsonValue value ||
                !value.TryGetValue<string>(out var path) ||
                string.IsNullOrWhiteSpace(path))
                return null;

            var canonical = Canon(path);
            return canonical.Length > 0 ? canonical : null;
        }

        private static HashSet<string> ReadBackupExceptPaths(JsonObject? backup) =>
            (backup?["Conf/ExceptApps"] as JsonArray ?? new JsonArray())
                .Select(ReadExceptionPath)
                .OfType<string>()
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

        private static JsonObject CreateException(string path) => new()
        {
            ["appName"] = Path.GetFileName(path).ToUpperInvariant(),
            ["appPath"] = ToForwardSlash(NormalizePath(path)),
            ["packageName"] = ""
        };

        public void SaveEditedBackupTo(string outPath)
        {
            if (_backupJson is null)
                throw new Exception(Loc.T("L_ErrNeedBackup"));

            var edited = (JsonObject)_backupJson.DeepClone();
            var exclusions = edited["Conf/ExceptApps"] as JsonArray;
            if (exclusions is null)
            {
                exclusions = new JsonArray();
                edited["Conf/ExceptApps"] = exclusions;
            }

            var vpnPaths = Items.Where(item => !item.InBackupExcept)
                .Select(item => Canon(item.Path))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            var omitted = 0;
            for (var index = exclusions.Count - 1; index >= 0; index--)
            {
                var path = ReadExceptionPath(exclusions[index]);
                if (GenerationProtection.IsProtectedPath(path))
                {
                    exclusions.RemoveAt(index);
                    omitted++;
                }
                else if (path is not null && vpnPaths.Contains(path))
                    exclusions.RemoveAt(index);
            }

            var knownExclusions = ReadBackupExceptPaths(edited);
            foreach (var item in Items)
            {
                if (item.InBackupExcept && item.CanChangeRouting && knownExclusions.Add(Canon(item.Path)))
                    exclusions.Add(CreateException(item.Path));
            }

            if (omitted > 0 && exclusions.Count == 0)
                throw new InvalidOperationException(Loc.T("L_ProtectionWouldEmptyList"));

            var opts = new JsonSerializerOptions { WriteIndented = true };
            File.WriteAllText(outPath, edited.ToJsonString(opts));
            _backupJson = edited;
            _backupExceptPaths = knownExclusions;

            _suppressRowItemHandling = true;
            try
            {
                foreach (var it in Items)
                {
                    if (it.IsRoutingProtected)
                        it.InBackupExcept = false;
                    it.AcceptBaseline();
                }
            }
            finally
            {
                _suppressRowItemHandling = false;
            }

            UpdateDirtyFromItems();
            RequestRefresh();
            ShowToast(omitted > 0 ? Loc.TF("L_BackupProtectionApplied", omitted) : Loc.T("L_ToastBackupSaved"));
            OnResetStateChanged();
        }

        public void SaveEditedBackupToLoadedFile()
        {
            if (string.IsNullOrWhiteSpace(_loadedBackupPath))
                throw new Exception(Loc.T("L_ErrLoadedBackupPathEmpty"));

            SaveEditedBackupTo(_loadedBackupPath);
        }

        // ==========================================================
        // Left “marking” logic (generator)
        // ==========================================================

        public void ApplyFilterAndMarkAll(string keyword, bool mark)
        {
            if (string.IsNullOrWhiteSpace(keyword))
                return;

            FilterText = keyword;

            if (Items.Count == 0)
                return;

            if (View == null)
                InitCollectionView();

            var f = (keyword ?? "").Trim().ToLowerInvariant();
            if (string.IsNullOrEmpty(f))
            {
                RequestRefresh();
                RefreshDerivedTexts();
                OnResetStateChanged();
                return;
            }

            var parts = f.Split(new[] { ' ', ',', '|', ';' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0)
            {
                RequestRefresh();
                RefreshDerivedTexts();
                OnResetStateChanged();
                return;
            }

            bool anyChanged = false;

            foreach (var r in Items)
            {
                if (!r.CanChangeRouting) continue;

                var exe = (r.ExeName ?? "").ToLowerInvariant();
                var path = (r.Path ?? "").ToLowerInvariant();

                bool match = false;
                foreach (var p in parts)
                {
                    if (exe.Contains(p) || path.Contains(p))
                    {
                        match = true;
                        break;
                    }
                }

                if (!match) continue;

                if (r.VpnOnly != mark)
                {
                    r.VpnOnly = mark;
                    anyChanged = true;
                }
            }

            if (anyChanged)
                MarkLeftWorkStarted();

            RequestRefresh();
            RefreshDerivedTexts();
            OnResetStateChanged();
        }

        public void ApplyEdgeChatGptPreset() => ApplyFilterAndMarkAll("Edge", true);
        public void ApplyChromePreset() => ApplyFilterAndMarkAll("Google", true);
        public void ApplyOperaPreset() => ApplyFilterAndMarkAll("Opera", true);
        public void ApplyDiscordPreset() => ApplyFilterAndMarkAll("discord", true);
        public void ApplyFirefoxPreset() => ApplyFilterAndMarkAll("Firefox", true);
        public void ApplyYandexPreset() => ApplyFilterAndMarkAll("yandex", true);

        public void SelectAllVpnOnly()
        {
            if (Items.Count == 0) return;

            bool anyChanged = false;
            foreach (var item in Items)
            {
                if (item.CanChangeRouting && !item.VpnOnly)
                {
                    item.VpnOnly = true;
                    anyChanged = true;
                }
            }

            if (anyChanged)
                MarkLeftWorkStarted();

            RefreshDerivedTexts();
            OnResetStateChanged();
        }

        public void SelectNoneVpnOnly()
        {
            if (Items.Count == 0) return;

            bool anyChanged = false;
            foreach (var item in Items)
            {
                if (item.CanChangeRouting && item.VpnOnly)
                {
                    item.VpnOnly = false;
                    anyChanged = true;
                }
            }

            if (anyChanged)
                MarkLeftWorkStarted();

            RefreshDerivedTexts();
            OnResetStateChanged();
        }

        public void ReverseVpnMarks()
        {
            if (!CanReverseVpnMarks) return;

            var wasSuppressed = _suppressRowItemHandling;
            _suppressRowItemHandling = true;
            try
            {
                // Change the whole generator list, not just the current filtered view.
                foreach (var item in Items)
                    if (item.CanChangeRouting)
                        item.VpnOnly = !item.VpnOnly;
            }
            finally
            {
                _suppressRowItemHandling = wasSuppressed;
            }

            MarkLeftWorkStarted();
            RefreshDerivedTexts();
            RequestRefresh();
            OnResetStateChanged();
            ShowToast(Loc.T("L_ToastVpnMarksReversed"));
        }

        public void MarkSelectedVpnOnly(Window window, bool vpnOnly)
        {
            if (Items.Count == 0) return;

            var dg = FindVisualChild<System.Windows.Controls.DataGrid>(window);
            if (dg == null) return;

            bool anyChanged = false;
            foreach (var sel in dg.SelectedItems.OfType<Models.RowItem>())
            {
                if (sel.CanChangeRouting && sel.VpnOnly != vpnOnly)
                {
                    sel.VpnOnly = vpnOnly;
                    anyChanged = true;
                }
            }

            if (anyChanged)
                MarkLeftWorkStarted();

            RefreshDerivedTexts();
            OnResetStateChanged();
        }

        // ==========================================================
        // FAIL-FAST INPUT VALIDATION
        // ==========================================================

        private static bool LooksLikeJsonFile(string path)
        {
            try
            {
                using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                if (!fs.CanRead) return false;

                var buf = new byte[4096];
                var n = fs.Read(buf, 0, buf.Length);
                if (n <= 0) return false;

                var s = Encoding.UTF8.GetString(buf, 0, n);

                for (int i = 0; i < s.Length; i++)
                {
                    var ch = s[i];
                    if (char.IsWhiteSpace(ch) || ch == '\uFEFF') continue;
                    return ch == '{' || ch == '[';
                }
                return false;
            }
            catch
            {
                return false;
            }
        }

        private static bool IsLikelyBackupJson(JsonObject root)
        {
            if (root == null) return false;

            bool hasExcept = root.TryGetPropertyValue("Conf/ExceptApps", out _);
            bool hasSplit = root.TryGetPropertyValue("Conf/appsSplitTunnelingEnabled", out _);
            bool hasRoute = root.TryGetPropertyValue("Conf/appsRouteMode", out _);
            bool hasServers = root.TryGetPropertyValue("Servers/serversList", out _);

            bool hasPlatform = root["AppPlatform"] is JsonValue platform &&
                               platform.TryGetValue<string>(out var platformName) &&
                               !string.IsNullOrWhiteSpace(platformName);

            if (hasServers) return true;
            if (hasExcept && hasRoute) return true;
            if (hasExcept && hasSplit) return true;
            if (hasPlatform && hasExcept) return true;

            return false;
        }

        private static bool IsProbablyPathLine(string s)
        {
            s = (s ?? "").Trim();
            if (s.Length == 0) return false;

            bool hasDrive = s.Length >= 3 && char.IsLetter(s[0]) && s[1] == ':' && (s[2] == '\\' || s[2] == '/');
            bool hasUnc = s.StartsWith(@"\\");

            bool hasSlash = s.Contains('\\') || s.Contains('/');

            if (!(hasDrive || hasUnc) && !hasSlash) return false;

            return true;
        }

        private void ShowInvalidFileMessage(string messageKey, string? details = null)
        {
            var msg = Loc.T(messageKey);
            if (!string.IsNullOrWhiteSpace(details))
                msg = Loc.TF("L_ErrWithDetails", msg, details);

            MessageBox.Show(msg, Loc.T("L_MsgError"), MessageBoxButton.OK, MessageBoxImage.Error);
        }

        // ==========================================================
        // LOADING
        // ==========================================================

        public void LoadBackup(string path)
        {
            if (!CanLoadBackup)
            {
                ShowToast(Loc.T("L_ToastReplaceBlocked"));
                MessageBox.Show(Loc.T("L_ErrReplaceBlocked"), Loc.T("L_MsgError"),
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            {
                ShowInvalidFileMessage("L_ErrFileNotFound");
                return;
            }

            if (!LooksLikeJsonFile(path))
            {
                ShowInvalidFileMessage("L_ErrBackupNotJson");
                return;
            }

            JsonObject? node;
            try
            {
                var text = File.ReadAllText(path);
                node = JsonNode.Parse(text) as JsonObject;
            }
            catch (JsonException jx)
            {
                ShowInvalidFileMessage("L_ErrBackupInvalidJson", jx.Message);
                return;
            }
            catch (Exception ex)
            {
                ShowInvalidFileMessage("L_ErrBackupReadFailed", ex.Message);
                return;
            }

            if (node == null)
            {
                ShowInvalidFileMessage("L_ErrBackupInvalid");
                return;
            }

            if (!IsLikelyBackupJson(node))
            {
                ShowInvalidFileMessage("L_ErrBackupNotBackup");
                return;
            }

            if (!BackupCompatibility.IsWindowsOrLegacyBackup(node))
            {
                ShowInvalidFileMessage("L_ErrBackupPlatform");
                return;
            }

            _backupJson = node;
            _loadedBackupPath = path;
            BackupPath = path;

            OnChanged(nameof(HasBackup));
            OnChanged(nameof(CanScan));
            OnChanged(nameof(CanLoadMaster));
            OnChanged(nameof(CanEditBackup));
            OnChanged(nameof(CanSaveEditedToLoadedFile));
            OnChanged(nameof(LoadBackupButtonText));

            _backupExceptPaths = ReadBackupExceptPaths(node);

            _suppressRowItemHandling = true;
            try
            {
                foreach (var it in Items)
                {
                    var inExcept = _backupExceptPaths.Contains(Canon(it.Path));
                    it.InBackupExcept = inExcept;
                    it.AcceptBaseline();
                }
            }
            finally
            {
                _suppressRowItemHandling = false;
            }

            UpdateDirtyFromItems();
            RequestRefresh();
            RefreshDerivedTexts();
            OnResetStateChanged();
        }

        public void LoadMasterList(string path)
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            {
                ShowInvalidFileMessage("L_ErrFileNotFound");
                return;
            }

            if (LooksLikeJsonFile(path))
            {
                ShowInvalidFileMessage("L_ErrMasterlistLooksJson");
                return;
            }

            List<string> lines;
            try
            {
                lines = File.ReadAllLines(path).ToList();
            }
            catch (Exception ex)
            {
                ShowInvalidFileMessage("L_ErrMasterlistReadFailed", ex.Message);
                return;
            }

            var parsed = lines
                .Select(x => (x ?? "").Trim())
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Select(NormalizePath)
                .Where(IsProbablyPathLine)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (parsed.Count == 0)
            {
                ShowInvalidFileMessage("L_ErrMasterlistEmpty");
                return;
            }

            Items.Clear();
            foreach (var p in parsed)
            {
                var inExcept = _backupExceptPaths.Contains(Canon(p));
                var row = new Models.RowItem
                {
                    Path = p,
                    ExeName = Path.GetFileName(p),
                    VpnOnly = false,
                    InBackupExcept = inExcept
                };
                row.AcceptBaseline();
                Items.Add(row);
            }

            MasterPath = path;
            RequestRefresh();
            RefreshDerivedTexts();
            UpdateDirtyFromItems();
            OnResetStateChanged();
        }

        public void ClearList()
        {
            Items.Clear();
            MasterPath = Loc.T("L_ListCleared");
            ScanStatus = Loc.T("L_StatusReady");
            ScanProgress = 0;

            RefreshDerivedTexts();
            OnChanged(nameof(IsEmpty));
            RequestRefresh();
            UpdateDirtyFromItems();
            OnResetStateChanged();
        }

        public async Task ScanSystemAsync(string? rootFolder = null)
        {
            if (IsScanning) return;

            try
            {
                IsScanning = true;

                ScanStatus = Loc.T("L_StatusScanning");
                ScanProgress = 0;

                string scanRoot;

                if (!string.IsNullOrWhiteSpace(rootFolder))
                {
                    scanRoot = NormalizePath(rootFolder);

                    if (!Directory.Exists(scanRoot))
                        throw new Exception(Loc.T("L_ErrFileNotFound"));
                }
                else
                {
                    var windowsDir = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
                    var systemDriveRoot = Path.GetPathRoot(windowsDir);

                    if (string.IsNullOrWhiteSpace(systemDriveRoot) || !Directory.Exists(systemDriveRoot))
                        throw new Exception(Loc.T("L_ErrSystemDrive"));

                    scanRoot = systemDriveRoot;
                }

                int dirsVisited = 0;
                int exesFound = 0;

                var exeList = await Task.Run(() => ScanExeFilesFull(scanRoot, ref dirsVisited, ref exesFound));

                Application.Current.Dispatcher.Invoke(() =>
                {
                    Items.Clear();

                    foreach (var exe in exeList)
                    {
                        var inExcept = _backupExceptPaths.Contains(Canon(exe));

                        var row = new Models.RowItem
                        {
                            Path = exe,
                            ExeName = Path.GetFileName(exe),
                            VpnOnly = false,
                            InBackupExcept = inExcept
                        };
                        row.AcceptBaseline();
                        Items.Add(row);
                    }

                    MasterPath = Loc.TF("L_ScannedCount", exeList.Count);
                    ScanStatus = Loc.TF("L_FoundCount", exeList.Count);
                    ScanProgress = 100;

                    RequestRefresh();
                    RefreshDerivedTexts();
                    UpdateDirtyFromItems();
                    OnResetStateChanged();
                });
            }
            catch (Exception ex)
            {
                ScanStatus = Loc.T("L_StatusError");
                MessageBox.Show(Loc.TF("L_ErrScanFailed", ex.Message), Loc.T("L_MsgError"),
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                IsScanning = false;
                OnResetStateChanged();
            }
        }

        private List<string> ScanExeFilesFull(string root, ref int visited, ref int exeCount)
        {
            var result = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var stack = new Stack<string>();
            stack.Push(root);

            while (stack.Count > 0)
            {
                var dir = stack.Pop();
                visited++;

                try
                {
                    foreach (var f in Directory.EnumerateFiles(dir, "*.exe", SearchOption.TopDirectoryOnly))
                    {
                        result.Add(NormalizePath(f));
                        exeCount++;
                    }
                }
                catch { }

                try
                {
                    foreach (var d in Directory.EnumerateDirectories(dir, "*", SearchOption.TopDirectoryOnly))
                        stack.Push(d);
                }
                catch { }

                if (visited % 200 == 0)
                {
                    var v = visited;
                    var s = stack.Count;
                    var e = exeCount;

                    var progress = (v + s) > 0 ? (100.0 * v / (v + s)) : 0.0;
                    if (progress < 0) progress = 0;
                    if (progress > 99.9) progress = 99.9;

                    Application.Current.Dispatcher.BeginInvoke(new Action(() =>
                    {
                        ScanProgress = progress;
                        ScanStatus = Loc.TF("L_StatusScanningProgress", v, e);
                    }), DispatcherPriority.Background);
                }
            }

            return result.ToList();
        }

        public void RequireReady()
        {
            if (_backupJson is null) throw new Exception(Loc.T("L_ErrNeedBackup"));
            if (Items.Count == 0) throw new Exception(Loc.T("L_ErrNeedList"));
        }

        public int SaveGeneratedBackup(string outPath)
        {
            RequireReady();
            if (_backupJson is null) throw new Exception(Loc.T("L_ErrNeedBackup"));

            var except = new JsonArray();
            var omitted = 0;
            foreach (var it in Items)
            {
                if (it.IsRoutingProtected)
                {
                    omitted++;
                    continue;
                }

                if (it.VpnOnly) continue;
                except.Add(CreateException(it.Path));
            }

            if (omitted > 0 && except.Count == 0 && !HasMarks)
                throw new InvalidOperationException(Loc.T("L_ProtectionWouldEmptyList"));

            var generated = (JsonObject)_backupJson.DeepClone();
            generated["Conf/ExceptApps"] = except;
            generated["Conf/appsSplitTunnelingEnabled"] = true;
            generated["Conf/appsRouteMode"] = 2;

            var opts = new JsonSerializerOptions { WriteIndented = true };
            File.WriteAllText(outPath, generated.ToJsonString(opts));

            ShowToast(Loc.T("L_ToastGeneratedBackupSaved"));
            return omitted;
        }

        private void RefreshDerivedTexts()
        {
            var vpnApps = Items
                .Where(x => x.CanChangeRouting && x.VpnOnly)
                .Select(x => (x.ExeName ?? "").Trim())
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Select(x => x.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? x[..^4] : x)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
                .ToList();

            var count = vpnApps.Count;
            if (count == 0)
            {
                VpnSummaryText = Loc.T("L_VpnSummaryZero");
                HasMoreVpnApps = false;
                VpnAppsAllList = "";
            }
            else
            {
                var preview = vpnApps.Take(5).ToList();
                var previewText = string.Join(", ", preview);
                VpnSummaryText = Loc.TF("L_VpnSummaryFormat", count, previewText);

                HasMoreVpnApps = count > 5;
                VpnAppsAllList = string.Join(Environment.NewLine, vpnApps);
            }
        }

        // ---- Local fix / utils ----

        public async Task FixLocalNowAsync(int lanMetric = 10, int vpnMetric = 5000)
        {
            if (!CanApplyLocalFix) return;

            IsLocalFixInProgress = true;
            try
            {
                var ps = BuildFixLocalNowPs(lanMetric, vpnMetric);
                var json = await RunPowerShellCaptureAsync(ps);

                var obj = JsonNode.Parse(json) as JsonObject
                          ?? throw new Exception(Loc.T("L_ErrFixLocalParse"));

                var backup = new LocalNowBackup
                {
                    LanAlias = obj["LanAlias"]?.GetValue<string>() ?? "",
                    VpnAlias = obj["VpnAlias"]?.GetValue<string>() ?? "",
                    LanIfIndex = obj["LanIfIndex"]?.GetValue<int>() ?? 0,
                    VpnIfIndex = obj["VpnIfIndex"]?.GetValue<int>() ?? 0,
                    LanOldMetric = obj["LanOldMetric"]?.GetValue<int>() ?? 0,
                    VpnOldMetric = obj["VpnOldMetric"]?.GetValue<int>() ?? 0,
                    LanNewMetric = obj["LanNewMetric"]?.GetValue<int>() ?? lanMetric,
                    VpnNewMetric = obj["VpnNewMetric"]?.GetValue<int>() ?? vpnMetric,
                };

                if (backup.LanIfIndex <= 0 || backup.VpnIfIndex <= 0)
                    throw new Exception(Loc.T("L_ErrFixLocalDetect"));

                _localNowBackup = backup;
                CanUndoLocalFix = true;
            }
            finally
            {
                IsLocalFixInProgress = false;
            }
        }

        public async Task UndoLocalNowAsync()
        {
            if (_localNowBackup == null)
                throw new Exception(Loc.T("L_ErrFixLocalNoBackup"));

            IsLocalFixInProgress = true;
            try
            {
                var b = _localNowBackup;

                var ps = $@"
$ErrorActionPreference='Stop';
Set-NetIPInterface -InterfaceIndex {b.LanIfIndex} -AddressFamily IPv4 -InterfaceMetric {b.LanOldMetric};
Set-NetIPInterface -InterfaceIndex {b.VpnIfIndex} -AddressFamily IPv4 -InterfaceMetric {b.VpnOldMetric};
'OK'
";
                _ = await RunPowerShellCaptureAsync(ps);

                _localNowBackup = null;
                CanUndoLocalFix = false;
            }
            finally
            {
                IsLocalFixInProgress = false;
            }
        }

        public async Task<string> RestoreInternetAsync()
        {
            IsLocalFixInProgress = true;
            try
            {
                var ps = BuildRestoreInternetPs();
                var output = await RunPowerShellCaptureAsync(ps);

                if (string.IsNullOrWhiteSpace(output))
                    return "OK";

                try
                {
                    var obj = JsonNode.Parse(output) as JsonObject;
                    var removed = obj?["Removed"]?.AsArray()
                        ?.Select(x => x?.ToString() ?? "")
                        .Where(x => !string.IsNullOrWhiteSpace(x))
                        .ToList();

                    if (removed != null && removed.Count > 0)
                        return string.Join(Environment.NewLine, removed);
                }
                catch
                {
                    // ignore parse and just return raw output
                }

                return output;
            }
            finally
            {
                IsLocalFixInProgress = false;
            }
        }

        private static string BuildFixLocalNowPs(int lanMetric, int vpnMetric)
        {
            return $@"
$ErrorActionPreference='Stop';

function Is-VpnName([string]$alias) {{
    if (-not $alias) {{ return $false }}
    $a = $alias.ToLower();
    $hints = @('amnezia','vpn','wireguard','wg','tun','tap','openvpn');
    foreach ($h in $hints) {{ if ($a -like ""*$h*"") {{ return $true }} }}
    return $false
}}

function Pick-LanCfg {{
    Get-NetIPConfiguration |
        Where-Object {{ $_.NetAdapter.Status -eq 'Up' -and $_.IPv4DefaultGateway }} |
        Where-Object {{ -not (Is-VpnName $_.InterfaceAlias) }} |
        Select-Object -First 1
}}

function Pick-VpnIf {{
    $ifs = Get-NetIPInterface -AddressFamily IPv4 |
        Where-Object {{ $_.ConnectionState -eq 'Connected' }};

    $cands = $ifs | Where-Object {{ Is-VpnName $_.InterfaceAlias }} | Sort-Object InterfaceMetric;
    if ($cands) {{ return ($cands | Select-Object -First 1) }}

    return $null
}}

$lanCfg = Pick-LanCfg
if (-not $lanCfg) {{ throw 'LAN not detected' }}
$lanIf = Get-NetIPInterface -AddressFamily IPv4 -InterfaceIndex $lanCfg.InterfaceIndex

$vpnIf = Pick-VpnIf
if (-not $vpnIf) {{ throw 'VPN not detected' }}

$lanOld = [int]$lanIf.InterfaceMetric
$vpnOld = [int]$vpnIf.InterfaceMetric

Set-NetIPInterface -InterfaceIndex $lanIf.InterfaceIndex -AddressFamily IPv4 -InterfaceMetric {lanMetric}
Set-NetIPInterface -InterfaceIndex $vpnIf.InterfaceIndex -AddressFamily IPv4 -InterfaceMetric {vpnMetric}

$result = [pscustomobject]@{{
    LanAlias = $lanIf.InterfaceAlias
    VpnAlias = $vpnIf.InterfaceAlias
    LanIfIndex = [int]$lanIf.InterfaceIndex
    VpnIfIndex = [int]$vpnIf.InterfaceIndex
    LanOldMetric = $lanOld
    VpnOldMetric = $vpnOld
    LanNewMetric = {lanMetric}
    VpnNewMetric = {vpnMetric}
}}

$result | ConvertTo-Json -Compress
";
        }

        private static string BuildRestoreInternetPs()
        {
            return @"
$ErrorActionPreference='Stop';

function Is-VpnLike([string]$alias, [string]$desc) {
    if ([string]::IsNullOrWhiteSpace($alias)) { $alias = '' }
    if ([string]::IsNullOrWhiteSpace($desc))  { $desc  = '' }

    $s = ($alias + ' ' + $desc).ToLowerInvariant()
    $hints = @('amnezia','wireguard','wg','openvpn','tap','tun','wintun','vpn')

    foreach ($h in $hints) {
        if ($s -like ('*' + $h + '*')) { return $true }
    }

    return $false
}

$removed = New-Object System.Collections.Generic.List[string]

$adapters = Get-NetAdapter -IncludeHidden | Where-Object {
    $_.Status -ne 'Disabled' -and (Is-VpnLike $_.Name $_.InterfaceDescription)
}

foreach ($a in $adapters) {
    try {
        Disable-NetAdapter -Name $a.Name -Confirm:$false -ErrorAction Stop | Out-Null
        $removed.Add($a.Name)
    }
    catch {
        try {
            & netsh interface set interface name=""$($a.Name)"" admin=disabled | Out-Null
            $removed.Add($a.Name)
        }
        catch {
        }
    }
}

[pscustomobject]@{
    Removed = @($removed)
} | ConvertTo-Json -Compress
";
        }

        private static async Task<string> RunPowerShellCaptureAsync(string script)
        {
            var psi = new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = "-NoProfile -ExecutionPolicy Bypass -Command -",
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8
            };

            using var p = Process.Start(psi);
            if (p == null)
                throw new Exception(Loc.T("L_ErrFixLocalStart"));

            await p.StandardInput.WriteAsync(script);
            p.StandardInput.Close();

            var stdout = await p.StandardOutput.ReadToEndAsync();
            var stderr = await p.StandardError.ReadToEndAsync();

            await p.WaitForExitAsync();

            if (p.ExitCode != 0)
            {
                var msg = string.IsNullOrWhiteSpace(stderr) ? stdout : stderr;
                msg = (msg ?? "").Trim();
                if (string.IsNullOrWhiteSpace(msg))
                    msg = Loc.T("L_ErrFixLocalFailed");

                throw new Exception(Loc.TF("L_ErrFixLocalFailedFmt", msg));
            }

            return (stdout ?? "").Trim();
        }

        private sealed class LocalNowBackup
        {
            public string LanAlias { get; set; } = "";
            public string VpnAlias { get; set; } = "";
            public int LanIfIndex { get; set; }
            public int VpnIfIndex { get; set; }
            public int LanOldMetric { get; set; }
            public int VpnOldMetric { get; set; }
            public int LanNewMetric { get; set; }
            public int VpnNewMetric { get; set; }
        }

        // =============================
        // Utils
        // =============================

        private static string NormalizePath(string path)
        {
            if (string.IsNullOrEmpty(path)) return "";

            var p = path.Trim()
                        .Trim('"')
                        .TrimStart('\uFEFF', '\u200B')
                        .Replace('/', '\\');

            while (p.Contains("\\\\"))
                p = p.Replace("\\\\", "\\");

            return p;
        }

        private static string ToForwardSlash(string p) => (p ?? "").Replace('\\', '/');

        private static string Canon(string p)
        {
            var n = NormalizePath(p);
            var f = ToForwardSlash(n);
            return f.Trim();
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

        private void OnChanged(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
