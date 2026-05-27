using ATSKeygen.ViewModels.Pages;
using Wpf.Ui.Abstractions.Controls;

namespace ATSKeygen.Views.Pages
{
    public partial class LicensesPage : INavigableView<LicensesViewModel>
    {
        public LicensesViewModel ViewModel { get; }

        public LicensesPage(LicensesViewModel viewModel)
        {
            ViewModel = viewModel;
            DataContext = this;

            InitializeComponent();
        }
    }
}
