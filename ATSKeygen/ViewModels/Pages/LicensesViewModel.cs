using ATSKeygen.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using Wpf.Ui.Abstractions.Controls;

namespace ATSKeygen.ViewModels.Pages
{
    public partial class LicensesViewModel : ObservableObject, INavigationAware
    {
        private readonly LicenseStoreService _licenseStoreService;
        private readonly LicenseKeyService _licenseKeyService;
        private readonly EmailService _emailService;
        private bool _isInitialized;

        public LicensesViewModel(LicenseStoreService licenseStoreService,
            LicenseKeyService licenseKeyService, EmailService emailService)
        {
            _licenseStoreService = licenseStoreService;
            _licenseKeyService = licenseKeyService;
            _emailService = emailService;
        }

        [ObservableProperty]
        private ObservableCollection<LicenseEntryViewModel> _licenses = new();

        [ObservableProperty]
        private LicenseEntryViewModel? _selectedLicense;

        [ObservableProperty]
        private ObservableCollection<string> _clientNames = new();

        [ObservableProperty]
        private ObservableCollection<string> _productNames = new();

        [ObservableProperty]
        private string _selectedClientName = string.Empty;

        [ObservableProperty]
        private string _selectedProductName = string.Empty;

        [ObservableProperty]
        private string _expiryDate = DateOnly.FromDateTime(DateTime.Today.AddYears(1)).ToString("yyyy-MM-dd");

        [ObservableProperty]
        private DateTime? _expiryDateDate = DateTime.Today.AddYears(1);

        [ObservableProperty]
        private int _maxUsers = 1;

        [ObservableProperty]
        private string _hwid = LicenseKeyService.GetHardwareId();

        [ObservableProperty]
        private string _searchTerm = string.Empty;

        [ObservableProperty]
        private bool _isBusy;

        [ObservableProperty]
        private string _statusMessage = string.Empty;

        private bool _suppressExpirySync;

        public async Task OnNavigatedToAsync()
        {
            if (_isInitialized)
                return;

            await ExecuteBusyActionAsync(LoadAllAsync);
            _isInitialized = true;
        }

        public Task OnNavigatedFromAsync() => Task.CompletedTask;

        [RelayCommand(CanExecute = nameof(CanLoad))]
        private async Task LoadLicensesAsync()
        {
            await ExecuteBusyActionAsync(LoadAllAsync);
        }

        [RelayCommand(CanExecute = nameof(CanLoad))]
        private async Task SearchAsync()
        {
            await ExecuteBusyActionAsync(async () =>
            {
                var rows = string.IsNullOrWhiteSpace(SearchTerm)
                    ? await _licenseStoreService.FetchAllAsync()
                    : await _licenseStoreService.SearchAsync(SearchTerm.Trim());

                Licenses.Clear();
                foreach (var vm in rows.Select(LicenseEntryViewModel.FromModel))
                    Licenses.Add(vm);
            });
        }

        [RelayCommand(CanExecute = nameof(CanGenerate))]
        private async Task GenerateLicenseAsync()
        {
            await ExecuteBusyActionAsync(async () =>
            {
                var clientId = await _licenseStoreService.GetClientIdByNameAsync(SelectedClientName);
                var productId = await _licenseStoreService.GetProductIdByNameAsync(SelectedProductName);

                var key = _licenseKeyService.GenerateLicense(
                    SelectedProductName, ExpiryDate, MaxUsers, Hwid);

                await _licenseStoreService.SaveLicenseAsync(
                    SelectedClientName, SelectedProductName, key,
                    ExpiryDate, MaxUsers, Hwid, clientId, productId);

                await RefreshLicensesAsync();
                StatusMessage = "License generated.";
            });
        }

        [RelayCommand(CanExecute = nameof(CanModify))]
        private async Task DeleteLicenseAsync()
        {
            if (SelectedLicense is null)
                return;

            var targetId = SelectedLicense.Id;
            await ExecuteBusyActionAsync(async () =>
            {
                await _licenseStoreService.DeleteLicenseAsync(targetId);
                StatusMessage = "License deleted.";
                await RefreshLicensesAsync();
                SelectedLicense = null;
            });
        }

        [RelayCommand(CanExecute = nameof(CanVerify))]
        private void VerifyLicense()
        {
            if (SelectedLicense is null || string.IsNullOrWhiteSpace(SelectedLicense.LicenseKey))
                return;

            var result = _licenseKeyService.VerifyLicense(SelectedLicense.LicenseKey);
            StatusMessage = result.Valid
                ? $"✓ Valid — {result.DaysLeft} day(s) left. {result.Reason}"
                : $"✗ Invalid — {result.Reason}";
        }

        [RelayCommand(CanExecute = nameof(CanVerify))]
        private void CopyKey()
        {
            if (SelectedLicense is not null && !string.IsNullOrWhiteSpace(SelectedLicense.LicenseKey))
            {
                Clipboard.SetText(SelectedLicense.LicenseKey);
                StatusMessage = "Key copied to clipboard.";
            }
        }

        [RelayCommand(CanExecute = nameof(CanVerify))]
        private void ExportKey()
        {
            if (SelectedLicense is null || string.IsNullOrWhiteSpace(SelectedLicense.LicenseKey))
                return;

            var dialog = new SaveFileDialog
            {
                Title = "Export License Key",
                FileName = $"{SelectedLicense.ClientName}_{SelectedLicense.Product}",
                DefaultExt = ".lic",
                Filter = "License files (*.lic)|*.lic|Text files (*.txt)|*.txt|All files (*.*)|*.*"
            };

            if (dialog.ShowDialog() != true)
                return;

            File.WriteAllText(dialog.FileName, SelectedLicense.LicenseKey);
            StatusMessage = $"Key exported to {Path.GetFileName(dialog.FileName)}";
        }

        [RelayCommand]
        private void CopyHwid()
        {
            Clipboard.SetText(LicenseKeyService.GetHardwareId());
            StatusMessage = "\u2713 Your HWID copied to clipboard.";
        }

        [RelayCommand(CanExecute = nameof(CanModify))]
        private async Task RenewLicenseAsync()
        {
            if (SelectedLicense is null) return;

            var targetId = SelectedLicense.Id;
            await ExecuteBusyActionAsync(async () =>
            {
                var newKey = _licenseKeyService.GenerateLicense(
                    SelectedLicense.Product, ExpiryDate, MaxUsers, Hwid);

                await _licenseStoreService.UpdateLicenseAsync(targetId, newKey, ExpiryDate, MaxUsers);
                await RefreshLicensesAsync();
                StatusMessage = "\u2713 License renewed.";
            });
        }

        [RelayCommand(CanExecute = nameof(CanExport))]
        private void ExportToCsv()
        {
            var dialog = new SaveFileDialog
            {
                Title = "Export Licenses",
                FileName = "licenses",
                DefaultExt = ".csv",
                Filter = "CSV files (*.csv)|*.csv"
            };
            if (dialog.ShowDialog() != true) return;

            var lines = new List<string> { "Id,Client,Product,LicenseKey,ExpiryDate,MaxUsers,HWID,DateGenerated" };
            lines.AddRange(Licenses.Select(l =>
                $"{l.Id},{Csv(l.ClientName)},{Csv(l.Product)},{Csv(l.LicenseKey)},{Csv(l.ExpiryDate)},{l.MaxUsers},{Csv(l.Hwid)},{Csv(l.DateGenerated)}"));

            File.WriteAllLines(dialog.FileName, lines);
            StatusMessage = $"\u2713 Exported {Licenses.Count} license(s) to {Path.GetFileName(dialog.FileName)}";
        }

        [RelayCommand(CanExecute = nameof(CanVerify))]
        private async Task SendByEmailAsync()
        {
            if (SelectedLicense is null) return;

            if (string.IsNullOrWhiteSpace(SelectedLicense.ClientEmail))
            {
                StatusMessage = "\u2717 No email on this client. Add one in the Clients page.";
                return;
            }

            await ExecuteBusyActionAsync(async () =>
            {
                await _emailService.SendLicenseAsync(
                    SelectedLicense.ClientEmail,
                    SelectedLicense.ClientName,
                    SelectedLicense.Product,
                    SelectedLicense.LicenseKey,
                    SelectedLicense.ExpiryDate);
                StatusMessage = $"\u2713 License sent to {SelectedLicense.ClientEmail}";
            });
        }

        [RelayCommand]
        private void StartNewLicense()
        {
            SelectedLicense = null;
            StatusMessage = string.Empty;
        }

        private async Task ExecuteBusyActionAsync(Func<Task> action)
        {
            if (IsBusy)
                return;

            try
            {
                IsBusy = true;
                StatusMessage = string.Empty;
                await action();
            }
            catch (Exception ex)
            {
                StatusMessage = ex.Message;
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task LoadAllAsync()
        {
            var licenseRows = await _licenseStoreService.FetchAllAsync();
            var clients = await _licenseStoreService.FetchClientsAsync();
            var products = await _licenseStoreService.FetchProductsAsync();

            Licenses.Clear();
            foreach (var vm in licenseRows.Select(LicenseEntryViewModel.FromModel))
                Licenses.Add(vm);

            ClientNames.Clear();
            foreach (var c in clients)
                ClientNames.Add(c.Name ?? string.Empty);

            ProductNames.Clear();
            foreach (var p in products)
                ProductNames.Add(p.Name ?? string.Empty);
        }

        private async Task RefreshLicensesAsync()
        {
            var rows = await _licenseStoreService.FetchAllAsync();
            Licenses.Clear();
            foreach (var vm in rows.Select(LicenseEntryViewModel.FromModel))
                Licenses.Add(vm);
        }

        private bool CanLoad() => !IsBusy;

        private bool CanGenerate() =>
            !IsBusy &&
            !string.IsNullOrWhiteSpace(SelectedClientName) &&
            !string.IsNullOrWhiteSpace(SelectedProductName) &&
            !string.IsNullOrWhiteSpace(ExpiryDate);

        private bool CanModify() => !IsBusy && SelectedLicense is not null;

        private bool CanVerify() => SelectedLicense is not null && !string.IsNullOrWhiteSpace(SelectedLicense.LicenseKey);

        private bool CanExport() => Licenses.Count > 0;

        private static string Csv(string? v)
        {
            v ??= string.Empty;
            return v.Contains(',') || v.Contains('"') ? $"\"{v.Replace("\"", "\"\"")}\"" : v;
        }

        partial void OnIsBusyChanged(bool value)
        {
            LoadLicensesCommand.NotifyCanExecuteChanged();
            SearchCommand.NotifyCanExecuteChanged();
            GenerateLicenseCommand.NotifyCanExecuteChanged();
            DeleteLicenseCommand.NotifyCanExecuteChanged();
            RenewLicenseCommand.NotifyCanExecuteChanged();
            ExportToCsvCommand.NotifyCanExecuteChanged();
            SendByEmailCommand.NotifyCanExecuteChanged();
        }

        partial void OnSelectedClientNameChanged(string value) =>
            GenerateLicenseCommand.NotifyCanExecuteChanged();

        partial void OnSelectedProductNameChanged(string value) =>
            GenerateLicenseCommand.NotifyCanExecuteChanged();

        partial void OnExpiryDateChanged(string value)
        {
            GenerateLicenseCommand.NotifyCanExecuteChanged();

            if (_suppressExpirySync)
                return;

            if (DateOnly.TryParse(value, out var d))
            {
                var dt = d.ToDateTime(TimeOnly.MinValue);
                if (ExpiryDateDate != dt)
                {
                    try
                    {
                        _suppressExpirySync = true;
                        ExpiryDateDate = dt;
                    }
                    finally
                    {
                        _suppressExpirySync = false;
                    }
                }
            }
        }

        partial void OnExpiryDateDateChanged(DateTime? value)
        {
            if (_suppressExpirySync)
                return;

            try
            {
                _suppressExpirySync = true;
                ExpiryDate = value?.ToString("yyyy-MM-dd") ?? string.Empty;
            }
            finally
            {
                _suppressExpirySync = false;
            }
        }

        partial void OnSelectedLicenseChanged(LicenseEntryViewModel? value)
        {
            if (value is null)
            {
                SelectedClientName = string.Empty;
                SelectedProductName = string.Empty;
                ExpiryDate = DateOnly.FromDateTime(DateTime.Today.AddYears(1)).ToString("yyyy-MM-dd");
                MaxUsers = 1;
                Hwid = LicenseKeyService.GetHardwareId();
            }
            else
            {
                SelectedClientName = value.ClientName;
                SelectedProductName = value.Product;
                ExpiryDate = value.ExpiryDate;
                MaxUsers = value.MaxUsers;
                Hwid = value.Hwid;
            }

            DeleteLicenseCommand.NotifyCanExecuteChanged();
            RenewLicenseCommand.NotifyCanExecuteChanged();
            VerifyLicenseCommand.NotifyCanExecuteChanged();
            CopyKeyCommand.NotifyCanExecuteChanged();
            ExportKeyCommand.NotifyCanExecuteChanged();
            SendByEmailCommand.NotifyCanExecuteChanged();
        }
    }
}
