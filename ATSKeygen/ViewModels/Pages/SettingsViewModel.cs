using ATSKeygen.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
using System.IO;
using System.Linq;
using Wpf.Ui.Abstractions.Controls;

namespace ATSKeygen.ViewModels.Pages
{
    public partial class SettingsViewModel : ObservableObject, INavigationAware
    {
        private readonly LicenseStoreService _licenseStoreService;
        private readonly SmtpSettingsService _smtpSettingsService;
        private readonly EmailService _emailService;
        private readonly PinService _pinService;
        private readonly LicenseKeyService _licenseKeyService;
        private bool _isInitialized = false;

        public SettingsViewModel(LicenseStoreService licenseStoreService,
            SmtpSettingsService smtpSettingsService,
            EmailService emailService,
            PinService pinService,
            LicenseKeyService licenseKeyService)
        {
            _licenseStoreService = licenseStoreService;
            _smtpSettingsService = smtpSettingsService;
            _emailService = emailService;
            _pinService = pinService;
            _licenseKeyService = licenseKeyService;
        }

        [ObservableProperty]
        private string _appVersion = string.Empty;

        [ObservableProperty]
        private string _statusMessage = string.Empty;

        [ObservableProperty]
        private bool _isBusy;

        // ── SMTP ──────────────────────────────────────────────────────────────────

        [ObservableProperty]
        private string _smtpHost = string.Empty;

        [ObservableProperty]
        private int _smtpPort = 587;

        [ObservableProperty]
        private string _smtpUser = string.Empty;

        [ObservableProperty]
        private string _smtpPassword = string.Empty;

        [ObservableProperty]
        private string _smtpFromAddress = string.Empty;

        [ObservableProperty]
        private string _smtpFromName = "ATS Solutions";

        [ObservableProperty]
        private bool _smtpUseSsl = true;

        [ObservableProperty]
        private string _emailStatusMessage = string.Empty;

        // ── PIN ───────────────────────────────────────────────────────────────────

        [ObservableProperty]
        private string _newPin = string.Empty;

        [ObservableProperty]
        private string _confirmPin = string.Empty;

        [ObservableProperty]
        private string _pinStatusMessage = string.Empty;

        [ObservableProperty]
        private bool _pinEnabled;

        // ── Signing Key ───────────────────────────────────────────────────────────

        [ObservableProperty]
        private string _signingKeyStatus = string.Empty;

        [ObservableProperty]
        private string _signingKeyStatusMessage = string.Empty;

        // ── Navigation ────────────────────────────────────────────────────────────

        public Task OnNavigatedToAsync()
        {
            if (!_isInitialized)
                InitializeViewModel();

            return Task.CompletedTask;
        }

        public Task OnNavigatedFromAsync() => Task.CompletedTask;

        private void InitializeViewModel()
        {
            AppVersion = $"ATSKeygen - {GetAssemblyVersion()}";
            LoadSmtpSettings();
            LoadPinState();
            LoadSigningKeyStatus();
            _isInitialized = true;
        }

        private string GetAssemblyVersion() =>
            System.Reflection.Assembly.GetExecutingAssembly().GetName().Version?.ToString()
            ?? string.Empty;

        // ── Database Maintenance ──────────────────────────────────────────────────

        [RelayCommand(CanExecute = nameof(CanAct))]
        private async Task BackupDatabaseAsync()
        {
            var dialog = new SaveFileDialog
            {
                Title = "Backup Database",
                FileName = $"licenses_backup_{DateTime.Today:yyyy-MM-dd}",
                DefaultExt = ".db",
                Filter = "SQLite Database (*.db)|*.db|All files (*.*)|*.*"
            };

            if (dialog.ShowDialog() != true)
                return;

            try
            {
                IsBusy = true;
                StatusMessage = string.Empty;
                await _licenseStoreService.BackupDatabaseAsync(dialog.FileName);
                StatusMessage = $"✓ Backup saved to {Path.GetFileName(dialog.FileName)}";
            }
            catch (Exception ex)
            {
                StatusMessage = $"✗ Backup failed: {ex.Message}";
            }
            finally
            {
                IsBusy = false;
            }
        }

        [RelayCommand(CanExecute = nameof(CanAct))]
        private async Task RestoreDatabaseAsync()
        {
            var dialog = new OpenFileDialog
            {
                Title = "Restore Database",
                DefaultExt = ".db",
                Filter = "SQLite Database (*.db)|*.db|All files (*.*)|*.*"
            };

            if (dialog.ShowDialog() != true)
                return;

            try
            {
                IsBusy = true;
                StatusMessage = string.Empty;
                await _licenseStoreService.RestoreDatabaseAsync(dialog.FileName);
                StatusMessage = "✓ Database restored. Navigate away and back to reload data.";
            }
            catch (Exception ex)
            {
                StatusMessage = $"✗ Restore failed: {ex.Message}";
            }
            finally
            {
                IsBusy = false;
            }
        }

        // ── License Signing Key ───────────────────────────────────────────────────

        private void LoadSigningKeyStatus()
        {
            var path = LicenseKeyService.GetPublicKeyFilePath();
            SigningKeyStatus = File.Exists(path)
                ? $"Key file: {path}"
                : "No key file found — generate a license first.";
        }

        [RelayCommand(CanExecute = nameof(CanAct))]
        private void ExportPublicKey()
        {
            try
            {
                var dialog = new SaveFileDialog
                {
                    Title = "Export Public Key",
                    FileName = "license_public_ec",
                    DefaultExt = ".pem",
                    Filter = "PEM files (*.pem)|*.pem|All files (*.*)|*.*"
                };

                if (dialog.ShowDialog() != true)
                    return;

                File.WriteAllText(dialog.FileName, _licenseKeyService.GetPublicKeyPem());
                SigningKeyStatusMessage = $"✓ Public key exported to {Path.GetFileName(dialog.FileName)}";
            }
            catch (Exception ex)
            {
                SigningKeyStatusMessage = $"✗ Export failed: {ex.Message}";
            }
        }

        // ── Email Delivery ────────────────────────────────────────────────────────

        private void LoadSmtpSettings()
        {
            var s = _smtpSettingsService.Settings;
            SmtpHost = s.Host;
            SmtpPort = s.Port;
            SmtpUser = s.User;
            SmtpPassword = s.Password;
            SmtpFromAddress = s.FromAddress;
            SmtpFromName = s.FromName;
            SmtpUseSsl = s.UseSsl;
        }

        [RelayCommand(CanExecute = nameof(CanAct))]
        private async Task SaveEmailSettingsAsync()
        {
            await ExecuteEmailActionAsync(() =>
            {
                var s = BuildSmtpSettingsFromFields();
                _smtpSettingsService.Save(s);
                LoadSmtpSettings();
                EmailStatusMessage = "✓ Email settings saved.";
                return Task.CompletedTask;
            });
        }

        [RelayCommand(CanExecute = nameof(CanAct))]
        private async Task SendTestEmailAsync()
        {
            await ExecuteEmailActionAsync(async () =>
            {
                var s = BuildSmtpSettingsFromFields();
                _smtpSettingsService.Save(s);
                LoadSmtpSettings();
                await _emailService.SendTestAsync();
                EmailStatusMessage = "✓ Test email sent. Check the inbox for the From Address.";
            });
        }

        private SmtpSettings BuildSmtpSettingsFromFields()
        {
            if (string.IsNullOrWhiteSpace(SmtpHost) || string.IsNullOrWhiteSpace(SmtpFromAddress))
                throw new InvalidOperationException("SMTP Host and From Address are required.");

            return new SmtpSettings
            {
                Host = SmtpHost.Trim(),
                Port = SmtpPort,
                User = SmtpUser?.Trim() ?? string.Empty,
                Password = SmtpPassword ?? string.Empty,
                FromAddress = SmtpFromAddress.Trim(),
                FromName = string.IsNullOrWhiteSpace(SmtpFromName) ? "ATS Solutions" : SmtpFromName.Trim(),
                UseSsl = SmtpUseSsl
            };
        }

        private async Task ExecuteEmailActionAsync(Func<Task> action)
        {
            if (IsBusy)
                return;

            try
            {
                IsBusy = true;
                EmailStatusMessage = string.Empty;
                StatusMessage = string.Empty;
                await action();
            }
            catch (Exception ex)
            {
                EmailStatusMessage = $"✗ {ex.Message}";
            }
            finally
            {
                IsBusy = false;
            }
        }

        // ── PIN Lock ──────────────────────────────────────────────────────────────

        private void LoadPinState()
        {
            PinEnabled = _pinService.IsEnabled;
        }

        [RelayCommand(CanExecute = nameof(CanAct))]
        private void SetPin()
        {
            PinStatusMessage = string.Empty;

            var pin     = NewPin?.Trim() ?? string.Empty;
            var confirm = ConfirmPin?.Trim() ?? string.Empty;

            if (string.IsNullOrWhiteSpace(pin) || string.IsNullOrWhiteSpace(confirm))
            {
                PinStatusMessage = "✗ Enter and confirm your PIN.";
                return;
            }

            if (pin != confirm)
            {
                PinStatusMessage = "✗ PIN entries do not match.";
                return;
            }

            if (pin.Length < 4 || pin.Length > 8 || pin.Any(ch => !char.IsDigit(ch)))
            {
                PinStatusMessage = "✗ PIN must be 4-8 digits.";
                return;
            }

            _pinService.Set(pin);
            NewPin = string.Empty;
            ConfirmPin = string.Empty;
            PinEnabled = _pinService.IsEnabled;
            PinStatusMessage = "✓ PIN saved. You'll be prompted on startup.";
        }

        [RelayCommand(CanExecute = nameof(CanAct))]
        private void ClearPin()
        {
            if (!_pinService.IsEnabled)
            {
                PinStatusMessage = "No PIN is set.";
                return;
            }

            _pinService.Clear();
            PinEnabled = _pinService.IsEnabled;
            PinStatusMessage = "✓ PIN removed.";
        }

        // ── Shared ────────────────────────────────────────────────────────────────

        private bool CanAct() => !IsBusy;

        partial void OnIsBusyChanged(bool value)
        {
            BackupDatabaseCommand.NotifyCanExecuteChanged();
            RestoreDatabaseCommand.NotifyCanExecuteChanged();
            SaveEmailSettingsCommand.NotifyCanExecuteChanged();
            SendTestEmailCommand.NotifyCanExecuteChanged();
            SetPinCommand.NotifyCanExecuteChanged();
            ClearPinCommand.NotifyCanExecuteChanged();
            ExportPublicKeyCommand.NotifyCanExecuteChanged();
        }
    }
}
