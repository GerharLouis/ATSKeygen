using CommunityToolkit.Mvvm.ComponentModel;
using System.Reflection;

namespace ATSKeygen.ViewModels.Pages
{
    public partial class AboutViewModel : ObservableObject
    {
        [ObservableProperty]
        private string _appVersion = string.Empty;

        public AboutViewModel()
        {
            var version = Assembly.GetExecutingAssembly().GetName().Version;
            AppVersion = version is not null
                ? $"v{version.Major}.{version.Minor}.{version.Build}"
                : "v3.4.2";
        }
    }
}
