using System.ComponentModel;
using AmneziaBackupBuilderWpf.Services;

namespace AmneziaBackupBuilderWpf.Models
{
    public class RowItem : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        private string _path = "";
        public string Path
        {
            get => _path;
            set
            {
                if (_path == value) return;
                _path = value ?? "";
                _isRoutingProtected = GenerationProtection.IsProtectedPath(_path);
                OnChanged(nameof(Path));
                OnChanged(nameof(IsRoutingProtected));
                OnChanged(nameof(CanChangeRouting));
                OnChanged(nameof(VpnOnly));
            }
        }

        private bool _isRoutingProtected;
        public bool IsRoutingProtected => _isRoutingProtected;
        public bool CanChangeRouting => !_isRoutingProtected;

        private string _exeName = "";
        public string ExeName
        {
            get => _exeName;
            set
            {
                if (_exeName == value) return;
                _exeName = value ?? "";
                OnChanged(nameof(ExeName));
            }
        }

        // Левая колонка: "через VPN" (пометка пользователя)
        private bool _vpnOnly;
        public bool VpnOnly
        {
            get => IsRoutingProtected || _vpnOnly;
            set
            {
                if (IsRoutingProtected || _vpnOnly == value) return;
                _vpnOnly = value;
                OnChanged(nameof(VpnOnly));
            }
        }

        // Истина = есть в Conf/ExceptApps => BYPASS VPN (мимо VPN)
        private bool _inBackupExcept;
        public bool InBackupExcept
        {
            get => _inBackupExcept;
            set
            {
                if (_inBackupExcept == value) return;
                _inBackupExcept = value;

                OnChanged(nameof(InBackupExcept));
                OnChanged(nameof(VpnInBackup));
                OnChanged(nameof(IsChangedFromBaseline));
            }
        }

        // Колонка "VPN в backup": галка = идет ЧЕРЕЗ VPN (то есть НЕ в ExceptApps)
        public bool VpnInBackup => !InBackupExcept;

        // ==== BASELINE / TRACK CHANGES ====
        private bool _baselineInBackupExcept;

        public bool IsChangedFromBaseline => _inBackupExcept != _baselineInBackupExcept;

        public void AcceptBaseline()
        {
            _baselineInBackupExcept = _inBackupExcept;
            OnChanged(nameof(IsChangedFromBaseline));
        }

        // NEW: откатить изменения строки к baseline (для контекстного меню)
        public void RevertToBaseline()
        {
            InBackupExcept = _baselineInBackupExcept;
        }

        private void OnChanged(string name) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
