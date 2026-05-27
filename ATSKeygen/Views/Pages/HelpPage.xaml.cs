using ATSKeygen.ViewModels.Pages;
using Wpf.Ui.Abstractions.Controls;

namespace ATSKeygen.Views.Pages
{
    public partial class HelpPage : INavigableView<HelpViewModel>
    {
        public HelpViewModel ViewModel { get; }

        public HelpPage(HelpViewModel viewModel)
        {
            ViewModel = viewModel;
            DataContext = this;

            InitializeComponent();
        }
    }
}
