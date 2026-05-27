using ATSKeygen.ViewModels.Pages;
using Wpf.Ui.Abstractions.Controls;

namespace ATSKeygen.Views.Pages
{
    public partial class ClientsPage : INavigableView<ClientsViewModel>
    {
        public ClientsViewModel ViewModel { get; }

        public ClientsPage(ClientsViewModel viewModel)
        {
            ViewModel = viewModel;
            DataContext = this;

            InitializeComponent();
        }
    }
}
