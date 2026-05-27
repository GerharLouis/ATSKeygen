using ATSKeygen.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using Wpf.Ui.Abstractions.Controls;

namespace ATSKeygen.ViewModels.Pages
{
    public partial class DashboardViewModel : ObservableObject, INavigationAware
    {
        private readonly LicenseStoreService _licenseStoreService;

        public DashboardViewModel(LicenseStoreService licenseStoreService)
        {
            _licenseStoreService = licenseStoreService;
        }

        [ObservableProperty]
        private int _totalLicenses;

        [ObservableProperty]
        private int _totalClients;

        [ObservableProperty]
        private int _totalProducts;

        [ObservableProperty]
        private int _activeClients;

        [ObservableProperty]
        private int _expiringCount;

        [ObservableProperty]
        private bool _isBusy;

        [ObservableProperty]
        private ObservableCollection<LicenseRow> _recentLicenses = new();

        [ObservableProperty]
        private ObservableCollection<LicenseRow> _expiringSoon = new();

        public async Task OnNavigatedToAsync() => await ExecuteBusyAsync(LoadAsync);

        public Task OnNavigatedFromAsync() => Task.CompletedTask;

        [RelayCommand(CanExecute = nameof(CanRefresh))]
        private async Task RefreshAsync() => await ExecuteBusyAsync(LoadAsync);

        private async Task LoadAsync()
        {
            var licenses = await _licenseStoreService.FetchAllAsync(orderDesc: true);
            var clients  = await _licenseStoreService.FetchClientsAsync();
            var products = await _licenseStoreService.FetchProductsAsync();

            TotalLicenses  = licenses.Count;
            TotalClients   = clients.Count;
            TotalProducts  = products.Count;
            ActiveClients  = clients.Count(c => c.IsActive != 0);

            var today  = DateOnly.FromDateTime(DateTime.Today);
            var cutoff = today.AddDays(30);

            var expiring = licenses
                .Where(l => DateOnly.TryParse(l.ExpiryDate, out var d) && d >= today && d <= cutoff)
                .OrderBy(l => l.ExpiryDate)
                .ToList();

            ExpiringCount = expiring.Count;

            RecentLicenses.Clear();
            foreach (var l in licenses.Take(5))
                RecentLicenses.Add(l);

            ExpiringSoon.Clear();
            foreach (var l in expiring.Take(8))
                ExpiringSoon.Add(l);
        }

        private async Task ExecuteBusyAsync(Func<Task> action)
        {
            if (IsBusy) return;
            try
            {
                IsBusy = true;
                await action();
            }
            finally
            {
                IsBusy = false;
            }
        }

        private bool CanRefresh() => !IsBusy;

        partial void OnIsBusyChanged(bool value) =>
            RefreshCommand.NotifyCanExecuteChanged();
    }
}
