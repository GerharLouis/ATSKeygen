using ATSKeygen.ViewModels.Pages;
using Wpf.Ui.Abstractions.Controls;

namespace ATSKeygen.Views.Pages
{
    public partial class AboutPage : INavigableView<AboutViewModel>
    {
        public AboutViewModel ViewModel { get; }

        public AboutPage(AboutViewModel viewModel)
        {
            ViewModel = viewModel;
            DataContext = this;

            InitializeComponent();
        }
    }
}
