using ATSKeygen.Services;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ATSKeygen.ViewModels.Pages
{
    public partial class LicenseEntryViewModel : ObservableObject
    {
        public LicenseEntryViewModel() { }

        public LicenseEntryViewModel(int id, string clientName, string product,
            string licenseKey, string expiryDate, int maxUsers, string hwid,
            string dateGenerated, string clientEmail)
        {
            Id = id;
            _clientName = clientName;
            _product = product;
            _licenseKey = licenseKey;
            _expiryDate = expiryDate;
            _maxUsers = maxUsers;
            _hwid = hwid;
            _dateGenerated = dateGenerated;
            _clientEmail = clientEmail;
        }

        public int Id { get; private set; }

        [ObservableProperty]
        private string _clientName = string.Empty;

        [ObservableProperty]
        private string _product = string.Empty;

        [ObservableProperty]
        private string _licenseKey = string.Empty;

        [ObservableProperty]
        private string _expiryDate = string.Empty;

        [ObservableProperty]
        private int _maxUsers = 1;

        [ObservableProperty]
        private string _hwid = string.Empty;

        [ObservableProperty]
        private string _dateGenerated = string.Empty;

        [ObservableProperty]
        private string _clientEmail = string.Empty;

        /// <summary>Returns "Expired", "ExpiringSoon", or "Valid" for row color-coding.</summary>
        public string ExpiryStatus
        {
            get
            {
                if (!DateOnly.TryParse(ExpiryDate, out var d)) return "Valid";
                var today = DateOnly.FromDateTime(DateTime.Today);
                if (d < today) return "Expired";
                if (d <= today.AddDays(30)) return "ExpiringSoon";
                return "Valid";
            }
        }

        public string ExpiryStatusLabel => ExpiryStatus switch
        {
            "Expired" => "Expired",
            "ExpiringSoon" => "Expiring Soon",
            _ => "Valid"
        };

        partial void OnExpiryDateChanged(string value)
        {
            OnPropertyChanged(nameof(ExpiryStatus));
            OnPropertyChanged(nameof(ExpiryStatusLabel));
        }

        public static LicenseEntryViewModel FromModel(LicenseRow row) =>
            new(row.Id,
                row.ClientName,
                row.Product,
                row.LicenseKey ?? string.Empty,
                row.ExpiryDate ?? string.Empty,
                row.MaxUsers ?? 1,
                row.Hwid ?? string.Empty,
                row.DateGenerated ?? string.Empty,
                row.ClientEmail ?? string.Empty);
    }
}
