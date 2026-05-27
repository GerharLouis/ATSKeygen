using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using ATSKeygen.Services;
using Wpf.Ui.Abstractions.Controls;

namespace ATSKeygen.ViewModels.Pages
{
    public partial class ClientsViewModel : ObservableObject, INavigationAware
    {
        private readonly LicenseStoreService _licenseStoreService;
        private bool _isInitialized;

        public ClientsViewModel(LicenseStoreService licenseStoreService)
        {
            _licenseStoreService = licenseStoreService;
        }

        [ObservableProperty]
        private ObservableCollection<ClientEntryViewModel> _clients = new();

        [ObservableProperty]
        private ClientEntryViewModel? _selectedClient;

        [ObservableProperty]
        private string _name = string.Empty;

        [ObservableProperty]
        private string _contactPerson = string.Empty;

        [ObservableProperty]
        private string _email = string.Empty;

        [ObservableProperty]
        private string _phone = string.Empty;

        [ObservableProperty]
        private string _country = string.Empty;

        [ObservableProperty]
        private string _notes = string.Empty;

        [ObservableProperty]
        private bool _isActive = true;

        [ObservableProperty]
        private bool _isBusy;

        [ObservableProperty]
        private string _statusMessage = string.Empty;

        public async Task OnNavigatedToAsync()
        {
            if (_isInitialized)
                return;

            await ExecuteBusyActionAsync(() => RefreshClientsAsync());
            _isInitialized = true;
        }

        public Task OnNavigatedFromAsync() => Task.CompletedTask;

        [RelayCommand(CanExecute = nameof(CanLoadClients))]
        private async Task LoadClientsAsync()
        {
            await ExecuteBusyActionAsync(() => RefreshClientsAsync());
        }

        [RelayCommand(CanExecute = nameof(CanAddClient))]
        private async Task CreateClientAsync()
        {
            await ExecuteBusyActionAsync(async () =>
            {
                var newId = await _licenseStoreService.SaveClientAsync(
                    Normalize(Name),
                    Normalize(ContactPerson),
                    Normalize(Email),
                    Normalize(Phone),
                    Normalize(Country),
                    Notes?.Trim() ?? string.Empty,
                    IsActive ? 1 : 0);

                await RefreshClientsAsync(newId);
                StatusMessage = "Client created.";
            });
        }

        [RelayCommand(CanExecute = nameof(CanModifyClient))]
        private async Task UpdateClientAsync()
        {
            if (SelectedClient is null)
                return;

            var targetId = SelectedClient.Id;
            await ExecuteBusyActionAsync(async () =>
            {
                await _licenseStoreService.UpdateClientAsync(
                    targetId,
                    Normalize(Name),
                    Normalize(ContactPerson),
                    Normalize(Email),
                    Normalize(Phone),
                    Normalize(Country),
                    IsActive ? 1 : 0,
                    Notes?.Trim() ?? string.Empty);

                await RefreshClientsAsync(targetId);
                StatusMessage = "Client updated.";
            });
        }

        [RelayCommand(CanExecute = nameof(CanModifyClient))]
        private async Task DeleteClientAsync()
        {
            if (SelectedClient is null)
                return;

            var targetId = SelectedClient.Id;
            await ExecuteBusyActionAsync(async () =>
            {
                await _licenseStoreService.DeleteClientAsync(targetId);
                StatusMessage = "Client deleted.";
                await RefreshClientsAsync();
                SelectedClient = null;
            });
        }

        [RelayCommand]
        private void StartNewClient()
        {
            SelectedClient = null;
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

        private async Task RefreshClientsAsync(int? selectId = null)
        {
            var items = await _licenseStoreService.FetchClientsAsync();
            var viewModels = items.Select(ClientEntryViewModel.FromModel).ToList();

            Clients.Clear();
            foreach (var vm in viewModels)
                Clients.Add(vm);

            if (selectId.HasValue)
            {
                SelectedClient = Clients.FirstOrDefault(c => c.Id == selectId.Value);
            }
            else if (SelectedClient is not null)
            {
                var match = Clients.FirstOrDefault(c => c.Id == SelectedClient.Id);
                SelectedClient = match;
            }
        }

        private static string Normalize(string value) => string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim();

        private bool CanLoadClients() => !IsBusy;

        private bool CanAddClient() => !IsBusy && !string.IsNullOrWhiteSpace(Name);

        private bool CanModifyClient() => !IsBusy && SelectedClient is not null;

        partial void OnIsBusyChanged(bool value)
        {
            LoadClientsCommand.NotifyCanExecuteChanged();
            CreateClientCommand.NotifyCanExecuteChanged();
            UpdateClientCommand.NotifyCanExecuteChanged();
            DeleteClientCommand.NotifyCanExecuteChanged();
        }

        partial void OnNameChanged(string value)
        {
            CreateClientCommand.NotifyCanExecuteChanged();
        }

        partial void OnSelectedClientChanged(ClientEntryViewModel? value)
        {
            if (value is null)
            {
                Name = string.Empty;
                ContactPerson = string.Empty;
                Email = string.Empty;
                Phone = string.Empty;
                Country = string.Empty;
                Notes = string.Empty;
                IsActive = true;
            }
            else
            {
                Name = value.Name;
                ContactPerson = value.ContactPerson;
                Email = value.Email;
                Phone = value.Phone;
                Country = value.Country;
                Notes = value.Notes;
                IsActive = value.IsActive;
            }

            UpdateClientCommand.NotifyCanExecuteChanged();
            DeleteClientCommand.NotifyCanExecuteChanged();
        }
    }
}
