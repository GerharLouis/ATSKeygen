using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using ATSKeygen.Services;
using Wpf.Ui.Controls;

namespace ATSKeygen.Views.Windows;

public partial class PinWindow : FluentWindow
{
    private readonly PinService _pinService;
    private int _failedAttempts;
    private const int MaxAttempts = 5;

    public PinWindow(PinService pinService)
    {
        _pinService = pinService;
        InitializeComponent();
        Loaded += (_, _) => PinBox.Focus();
    }

    private void UnlockButton_Click(object sender, RoutedEventArgs e) => TryUnlock();

    private void PinBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
            TryUnlock();
    }

    private void TryUnlock()
    {
        var pin = PinBox.Password;

        if (string.IsNullOrWhiteSpace(pin))
        {
            ShowError("Please enter your PIN.");
            return;
        }

        if (_pinService.Verify(pin))
        {
            DialogResult = true;
            return;
        }

        PinBox.Clear();
        _failedAttempts++;
        int remaining = MaxAttempts - _failedAttempts;

        if (remaining <= 0)
        {
            ShowError("Too many failed attempts. Access denied.");
            Task.Delay(1500).ContinueWith(_ => Dispatcher.Invoke(() =>
            {
                DialogResult = false;
            }));
            return;
        }

        ShowError($"Incorrect PIN — {remaining} attempt(s) remaining.");
    }

    private void ShowError(string message)
    {
        ErrorText.Text = message;
        ErrorText.Visibility = Visibility.Visible;
    }
}