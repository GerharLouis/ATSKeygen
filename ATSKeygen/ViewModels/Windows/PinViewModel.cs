using ATSKeygen.Services;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ATSKeygen.ViewModels.Windows
{
    public partial class PinViewModel : ObservableObject
    {
        private readonly PinService _pinService;

        [ObservableProperty]
        private string _errorMessage = string.Empty;

        public bool Verified { get; private set; }

        public event Action? VerificationSucceeded;

        public PinViewModel(PinService pinService)
        {
            _pinService = pinService;
        }

        public void SubmitPin(string pin)
        {
            if (_pinService.Verify(pin))
            {
                Verified = true;
                VerificationSucceeded?.Invoke();
            }
            else
            {
                ErrorMessage = "Incorrect PIN. Please try again.";
            }
        }
    }
}
