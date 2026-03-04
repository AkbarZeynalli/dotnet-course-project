using System.Windows;
using AdobeStockImageAnalyzer.UI.ViewModels;

namespace AdobeStockImageAnalyzer.UI;

public partial class MainWindow : Window
{
    public MainWindow(MainWindowViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
}