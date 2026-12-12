using System.ComponentModel;
using System.Runtime.CompilerServices;
using AmneziaBackupBuilderWpf.Localization;
using AmneziaBackupBuilderWpf.Services;

namespace AmneziaBackupBuilderWpf.ViewModels
{
    public sealed class ConfigExchangeVm : INotifyPropertyChanged
    {
        private readonly ConfigExchangeService _svc = new();

        private string _shareBackupPath = "";
        private string _templatePath = "";
        private string _myBackupPath = "";

        private string _statusText = "";
        private string _shareInfoText = "";
        private string _applyInfoText = "";

        private bool _hasCreatedTemplate;
        private bool _normalizePaths = true;
        private bool _expandPathsOnThisPc = true;
        private bool _overrideAdvancedSettings = false;

        // Internal
        private string? _templateJson;

        public event PropertyChangedEventHandler? PropertyChanged;

        public string ShareBackupPath { get => _shareBackupPath; set { _shareBackupPath = value; OnPropertyChanged(); } }
        public string TemplatePath { get => _templatePath; set { _templatePath = value; OnPropertyChanged(); } }
        public string MyBackupPath { get => _myBackupPath; set { _myBackupPath = value; OnPropertyChanged(); } }

        public string StatusText { get => _statusText; set { _statusText = value; OnPropertyChanged(); } }
        public string ShareInfoText { get => _shareInfoText; set { _shareInfoText = value; OnPropertyChanged(); } }
        public string ApplyInfoText { get => _applyInfoText; set { _applyInfoText = value; OnPropertyChanged(); } }

        public bool HasCreatedTemplate { get => _hasCreatedTemplate; set { _hasCreatedTemplate = value; OnPropertyChanged(); } }

        public bool NormalizePaths { get => _normalizePaths; set { _normalizePaths = value; OnPropertyChanged(); } }
        public bool ExpandPathsOnThisPc { get => _expandPathsOnThisPc; set { _expandPathsOnThisPc = value; OnPropertyChanged(); } }

        public bool OverrideAdvancedSettings { get => _overrideAdvancedSettings; set { _overrideAdvancedSettings = value; OnPropertyChanged(); } }

        public void SelectBackupForTemplate(string path)
        {
            ShareBackupPath = path;
            StatusText = Loc.T("L_ConfigExchangeShareSelected");
            ShareInfoText = "";
            HasCreatedTemplate = false;
            _templateJson = null;
        }

        public void CreateTemplate()
        {
            if (string.IsNullOrWhiteSpace(ShareBackupPath))
                throw new System.Exception(Loc.T("L_ConfigExchangeErrNeedBackup"));

            var result = _svc.CreateTemplateFromBackup(
                ShareBackupPath,
                normalizePaths: NormalizePaths);

            _templateJson = result.TemplateJson;
            HasCreatedTemplate = true;

            ShareInfoText = Loc.TF("L_ConfigExchangeTemplateCreatedFmt", result.TotalPaths, result.MissingOnThisPc);
            StatusText = Loc.T("L_ConfigExchangeStatusReady");
        }

        public void SaveTemplate(string savePath)
        {
            if (_templateJson == null)
                throw new System.Exception(Loc.T("L_ConfigExchangeErrNeedTemplateCreateFirst"));

            _svc.SaveText(savePath, _templateJson);
            StatusText = Loc.T("L_ConfigExchangeTemplateSaved");
        }

        public void SelectTemplate(string path)
        {
            TemplatePath = path;
            ApplyInfoText = "";
            StatusText = Loc.T("L_ConfigExchangeTemplateSelected");
        }

        public void SelectMyBackupForApply(string path)
        {
            MyBackupPath = path;
            StatusText = Loc.T("L_ConfigExchangeApplyBackupSelected");
        }

        public void BuildWorkingBackup(string saveBackupPath)
        {
            if (string.IsNullOrWhiteSpace(TemplatePath))
                throw new System.Exception(Loc.T("L_ConfigExchangeErrNeedTemplate"));

            if (string.IsNullOrWhiteSpace(MyBackupPath))
                throw new System.Exception(Loc.T("L_ConfigExchangeErrNeedBackup"));

            var result = _svc.BuildWorkingBackup(
                templatePath: TemplatePath,
                myBackupPath: MyBackupPath,
                savePath: saveBackupPath,
                expandPathsOnThisPc: ExpandPathsOnThisPc,
                overrideAdvancedSettings: OverrideAdvancedSettings);

            var message = Loc.TF("L_ConfigExchangeBuiltFmt", result.TotalPaths, result.MissingOnThisPc);
            if (result.OmittedProtectedPaths > 0)
                message += "\n" + Loc.TF("L_BackupProtectionApplied", result.OmittedProtectedPaths);
            ApplyInfoText = message;
            StatusText = Loc.T("L_ConfigExchangeBuiltSaved");
        }

        private void OnPropertyChanged([CallerMemberName] string? name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
