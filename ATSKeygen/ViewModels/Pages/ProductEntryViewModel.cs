using ATSKeygen.Models;

namespace ATSKeygen.ViewModels.Pages
{
    public partial class ProductEntryViewModel : ObservableObject
    {
        public ProductEntryViewModel()
        {
        }

        public ProductEntryViewModel(int id, string name, string productVersion, string description,
            string sku, string licenseType, int maxUsersDefault, int graceDays,
            bool isActive, string createdAt)
        {
            Id = id;
            _name = name;
            _productVersion = productVersion;
            _description = description;
            _sku = sku;
            _licenseType = licenseType;
            _maxUsersDefault = maxUsersDefault;
            _graceDays = graceDays;
            _isActive = isActive;
            _createdAt = createdAt;
        }

        public int Id { get; private set; }

        [ObservableProperty]
        private string _name = string.Empty;

        [ObservableProperty]
        private string _productVersion = string.Empty;

        [ObservableProperty]
        private string _description = string.Empty;

        [ObservableProperty]
        private string _sku = string.Empty;

        [ObservableProperty]
        private string _licenseType = string.Empty;

        [ObservableProperty]
        private int _maxUsersDefault;

        [ObservableProperty]
        private int _graceDays;

        [ObservableProperty]
        private bool _isActive;

        [ObservableProperty]
        private string _createdAt = string.Empty;

        public static ProductEntryViewModel FromModel(Product product)
        {
            return new ProductEntryViewModel(
                product.Id,
                product.Name ?? string.Empty,
                product.Version ?? string.Empty,
                product.Description ?? string.Empty,
                product.Sku ?? string.Empty,
                product.LicenseType ?? string.Empty,
                product.MaxUsersDefault,
                product.GraceDays,
                product.IsActive != 0,
                product.CreatedAt ?? string.Empty
            );
        }
    }
}
