using ATSKeygen.Models;

namespace ATSKeygen.ViewModels.Pages
{
    public partial class ClientEntryViewModel : ObservableObject
    {
        public ClientEntryViewModel()
        {
        }

        public ClientEntryViewModel(int id, string name, string contactPerson,
            string email, string phone, string country, string notes,
            bool isActive, string createdAt)
        {
            Id = id;
            _name = name;
            _contactPerson = contactPerson;
            _email = email;
            _phone = phone;
            _country = country;
            _notes = notes;
            _isActive = isActive;
            _createdAt = createdAt;
        }

        public int Id { get; private set; }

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
        private bool _isActive;

        [ObservableProperty]
        private string _createdAt = string.Empty;

        public static ClientEntryViewModel FromModel(Client client)
        {
            return new ClientEntryViewModel(
                client.Id,
                client.Name ?? string.Empty,
                client.ContactPerson ?? string.Empty,
                client.Email ?? string.Empty,
                client.Phone ?? string.Empty,
                client.Country ?? string.Empty,
                client.Notes ?? string.Empty,
                client.IsActive != 0,
                client.CreatedAt ?? string.Empty
            );
        }
    }
}
