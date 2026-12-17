using PersonalMovieLibrary.ViewModels;
using System.Windows;

namespace PersonalMovieLibrary.Views;

public partial class AdminWindow : Window
{
    public AdminWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
}
