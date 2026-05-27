using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using ATSKeygen.Services;
using Wpf.Ui.Abstractions.Controls;

namespace ATSKeygen.ViewModels.Pages
{
    public partial class ProductsViewModel : ObservableObject, INavigationAware
    {
        private readonly LicenseStoreService _licenseStoreService;
        private bool _isInitialized;

        public ProductsViewModel(LicenseStoreService licenseStoreService)
        {
            _licenseStoreService = licenseStoreService;
        }

        [ObservableProperty]
        private ObservableCollection<ProductEntryViewModel> _products = new();

        [ObservableProperty]
        private ProductEntryViewModel? _selectedProduct;

        [ObservableProperty]
        private string _name = string.Empty;

        [ObservableProperty]
        private string _productVersion = string.Empty;

        [ObservableProperty]
        private string _description = string.Empty;

        [ObservableProperty]
        private string _sku = string.Empty;

        [ObservableProperty]
        private string _licenseType = "perpetual";

        [ObservableProperty]
        private int _maxUsersDefault = 1;

        [ObservableProperty]
        private int _graceDays = 7;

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

            await ExecuteBusyActionAsync(() => RefreshProductsAsync());
            _isInitialized = true;
        }

        public Task OnNavigatedFromAsync() => Task.CompletedTask;

        [RelayCommand(CanExecute = nameof(CanLoadProducts))]
        private async Task LoadProductsAsync()
        {
            await ExecuteBusyActionAsync(() => RefreshProductsAsync());
        }

        [RelayCommand(CanExecute = nameof(CanAddProduct))]
        private async Task CreateProductAsync()
        {
            await ExecuteBusyActionAsync(async () =>
            {
                var newId = await _licenseStoreService.SaveProductAsync(
                    Normalize(Name),
                    Normalize(Sku),
                    Normalize(LicenseType),
                    Normalize(ProductVersion),
                    MaxUsersDefault,
                    GraceDays,
                    Description?.Trim() ?? string.Empty);

                await RefreshProductsAsync(newId);
                StatusMessage = "Product created.";
            });
        }

        [RelayCommand(CanExecute = nameof(CanModifyProduct))]
        private async Task UpdateProductAsync()
        {
            if (SelectedProduct is null)
                return;

            var targetId = SelectedProduct.Id;
            await ExecuteBusyActionAsync(async () =>
            {
                await _licenseStoreService.UpdateProductAsync(
                    targetId,
                    Normalize(Name),
                    Normalize(Sku),
                    Normalize(LicenseType),
                    Normalize(ProductVersion),
                    MaxUsersDefault,
                    GraceDays,
                    IsActive ? 1 : 0,
                    Description?.Trim() ?? string.Empty);

                await RefreshProductsAsync(targetId);
                StatusMessage = "Product updated.";
            });
        }

        [RelayCommand(CanExecute = nameof(CanModifyProduct))]
        private async Task DeleteProductAsync()
        {
            if (SelectedProduct is null)
                return;

            var targetId = SelectedProduct.Id;
            await ExecuteBusyActionAsync(async () =>
            {
                await _licenseStoreService.DeleteProductAsync(targetId);
                StatusMessage = "Product deleted.";
                await RefreshProductsAsync();
                SelectedProduct = null;
            });
        }

        [RelayCommand]
        private void StartNewProduct()
        {
            SelectedProduct = null;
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

        private async Task RefreshProductsAsync(int? selectId = null)
        {
            var items = await _licenseStoreService.FetchProductsAsync();
            var viewModels = items.Select(ProductEntryViewModel.FromModel).ToList();

            Products.Clear();
            foreach (var vm in viewModels)
                Products.Add(vm);

            if (selectId.HasValue)
            {
                SelectedProduct = Products.FirstOrDefault(p => p.Id == selectId.Value);
            }
            else if (SelectedProduct is not null)
            {
                var match = Products.FirstOrDefault(p => p.Id == SelectedProduct.Id);
                SelectedProduct = match;
            }
        }

        private static string Normalize(string value) => string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim();

        private bool CanLoadProducts() => !IsBusy;

        private bool CanAddProduct() => !IsBusy && !string.IsNullOrWhiteSpace(Name);

        private bool CanModifyProduct() => !IsBusy && SelectedProduct is not null;

        partial void OnIsBusyChanged(bool value)
        {
            LoadProductsCommand.NotifyCanExecuteChanged();
            CreateProductCommand.NotifyCanExecuteChanged();
            UpdateProductCommand.NotifyCanExecuteChanged();
            DeleteProductCommand.NotifyCanExecuteChanged();
        }

        partial void OnNameChanged(string value)
        {
            CreateProductCommand.NotifyCanExecuteChanged();
        }

        partial void OnSelectedProductChanged(ProductEntryViewModel? value)
        {
            if (value is null)
            {
                Name = string.Empty;
                ProductVersion = string.Empty;
                Description = string.Empty;
                Sku = string.Empty;
                LicenseType = "perpetual";
                MaxUsersDefault = 1;
                GraceDays = 7;
                IsActive = true;
            }
            else
            {
                Name = value.Name;
                ProductVersion = value.ProductVersion;
                Description = value.Description;
                Sku = value.Sku;
                LicenseType = value.LicenseType;
                MaxUsersDefault = value.MaxUsersDefault;
                GraceDays = value.GraceDays;
                IsActive = value.IsActive;
            }

            UpdateProductCommand.NotifyCanExecuteChanged();
            DeleteProductCommand.NotifyCanExecuteChanged();
        }
    }
}
